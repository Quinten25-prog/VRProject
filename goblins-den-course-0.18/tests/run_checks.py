#!/usr/bin/env python3
"""Run with Python 3, .NET 8 SDK, and Godot 4.6.1 .NET on PATH."""
import argparse
import os
from pathlib import Path
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--godot', default='godot', help='Path to the Godot .NET executable')
parser.add_argument('--rendered', action='store_true', help='Also run a software-rendered smoke test using xvfb-run')
parser.add_argument('--package-source', help='Optional offline GodotSharp/Tools/nupkgs directory')
args = parser.parse_args()
logs = ROOT / 'tests' / 'results'
logs.mkdir(exist_ok=True)


def run(name, command, *, reject_errors=False, required=None, timeout=120):
    print(f'Running {name}...', flush=True)
    result = subprocess.run(command, cwd=ROOT, text=True, stdout=subprocess.PIPE,
                            stderr=subprocess.STDOUT, timeout=timeout,
                            env={**os.environ, 'LIBGL_ALWAYS_SOFTWARE': '1'})
    (logs / f'{name}.log').write_text(result.stdout)
    failed = result.returncode != 0 or (required and required not in result.stdout)
    if reject_errors and re.search(r'(^ERROR:|SCRIPT ERROR:|Unhandled exception|CHECKS FAILED|^WARNING:.*leaked)', result.stdout, re.M):
        failed = True
    if failed:
        print(result.stdout)
        raise SystemExit(f'FAILED: {name} (exit {result.returncode}); see {logs}')
    print(f'PASS: {name}', flush=True)


run('references', [sys.executable, 'tests/check_project.py'])
restore = ['dotnet', 'restore', 'GoblinsDen.csproj']
if args.package_source:
    # The engine ships all four required packages. No network/audit query is possible in this mode.
    restore += ['--source', args.package_source, '-p:NuGetAudit=false']
run('restore', restore)
run('debug-build', ['dotnet', 'build', 'GoblinsDen.csproj', '--no-restore', '--nologo', '-warnaserror'])
run('release-build', ['dotnet', 'build', 'GoblinsDen.csproj', '--no-restore', '--nologo', '-c', 'ExportRelease', '-warnaserror'])
run('import', [args.godot, '--headless', '--editor', '--path', '.', '--import'], reject_errors=True)
for name, scene in [('room-editor', 'res://scenes/rooms/base_room.tscn'), ('door-editor', 'res://scenes/door/door.tscn')]:
    run(name, [args.godot, '--headless', '--editor', '--path', '.', scene, '--quit-after', '300', '--max-fps', '60'], reject_errors=True)
run('integration', [args.godot, '--headless', '--path', '.', 'res://tests/conversion_checks.tscn'],
    reject_errors=True, required='CONVERSION CHECKS PASSED:')
smoke_failures = []
try:
    run('main-scene', [args.godot, '--headless', '--path', '.', '--quit-after', '180', '--max-fps', '60'], reject_errors=True)
except SystemExit as error:
    smoke_failures.append(str(error))
if args.rendered:
    run('rendered-integration', ['xvfb-run', '-a', args.godot, '--path', '.', '--audio-driver', 'Dummy',
        '--rendering-method', 'gl_compatibility', 'res://tests/conversion_checks.tscn'],
        reject_errors=True, required='CONVERSION CHECKS PASSED:', timeout=180)
    try:
        run('rendered-main-scene', ['xvfb-run', '-a', args.godot, '--path', '.', '--audio-driver', 'Dummy',
            '--rendering-method', 'gl_compatibility', '--quit-after', '180', '--max-fps', '60'], reject_errors=True)
    except SystemExit as error:
        smoke_failures.append(str(error))
if smoke_failures:
    raise SystemExit('\n'.join(smoke_failures))
print(f'All checks passed. Logs: {logs}')
