#!/usr/bin/env python3
"""Check serialized script paths and C# export bindings without starting Godot."""
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
errors = []
exports = set()
for script in ROOT.rglob('*.cs'):
    if '.godot' in script.parts:
        continue
    text = script.read_text()
    if not re.search(r'partial class ' + script.stem + r'\b', text):
        errors.append(f'{script}: class name must match file name')
    exports.update(re.findall(r'\[Export\]\s+public\s+[\w.<>]+\s+(\w+)', text))
for asset in [*ROOT.rglob('*.tscn'), *ROOT.rglob('*.tres'), ROOT / 'project.godot']:
    text = asset.read_text()
    for path in re.findall(r'"\*?(res://[^"\n]+)"', text):
        if not (ROOT / path.removeprefix('res://')).exists():
            errors.append(f'{asset}: missing {path}')
        if path.endswith('.gd'):
            errors.append(f'{asset}: obsolete GDScript reference {path}')
    for names in re.findall(r'node_paths=PackedStringArray\(([^)]+)\)', text):
        for name in re.findall(r'"([^"]+)"', names):
            if name not in exports:
                errors.append(f'{asset}: node export {name} has no C# declaration')
if list(ROOT.rglob('*.gd')):
    errors.append('GDScript files remain')
assert not errors, '\n'.join(errors)
print(f'PASS: serialized resource paths, script names and node exports ({len(exports)} exports)')
