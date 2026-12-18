using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

/// <summary>Integration checks executed by the actual Godot .NET runtime.</summary>
public partial class ConversionChecks : Node
{
    private int _assertions;
    private World _world;
    private void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        _assertions++;
        GD.Print("PASS: " + message);
    }
    private async Task Frames(int count = 2)
    {
        for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
    private async Task Wait(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    private static T[] Descendants<T>(Node node) where T : Node => node.GetChildren()
        .SelectMany(child => (child is T match ? new[] { match } : Array.Empty<T>()).Concat(Descendants<T>(child))).ToArray();
    public override void _Ready() => Callable.From(Run).CallDeferred();
    private async void Run()
    {
        try
        {
            // A timeout makes a broken pause/state machine fail instead of hanging the runner.
            var watchdog = new Timer { WaitTime = 90, OneShot = true, ProcessMode = ProcessModeEnum.Always, IgnoreTimeScale = true };
            AddChild(watchdog);
            watchdog.Timeout += () => { GD.PushError("CHECK TIMEOUT"); GetTree().Quit(1); };
            watchdog.Start();
            Check(GameEvents.Instance != null && GameState.Instance != null && AudioManager.Instance != null && FxHelper.Instance != null, "all C# autoloads registered");
            CheckResources();
            _world = GD.Load<PackedScene>("res://scenes/world/world.tscn").Instantiate<World>();
            AddChild(_world);
            await Frames(5);
            if (DisplayServer.GetName() != "headless")
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                System.IO.Directory.CreateDirectory(ProjectSettings.GlobalizePath("res://tests/results"));
                GetViewport().GetTexture().GetImage().SavePng("res://tests/results/gameplay.png");
            }
            var level = GameState.Instance.CurrentLevel;
            var player = GameState.Instance.CurrentPlayer;
            Check(level != null && player != null && player.IsInsideTree(), "world loads level and player");
            Check(player.CurrentState == Player.State.Moving, "player starts moving");
            Check(player.Acceleration == 30 && player.Gravity == 0.98f && player.WalkSpeed == 3 && player.RunSpeed == 5, "serialized player exports restored");
            Check(player.Equipment.WeaponPlaceholder != null && player.Equipment.ShieldPlaceholder != null, "exported NodePaths resolve");
            var enemies = Descendants<Enemy>(level);
            Check(enemies.Length > 0 && enemies.All(e => e.Speed == 2 && e.Health.MaxLife > 0), "enemy exports and inherited scenes restored");
            Check(enemies.All(e => e.Equipment.HasWeapon()), "enemies equip weapons on ready");
            Check(Descendants<BaseRoom>(level).Length > 0, "room C# scripts instantiate");
            Check(Descendants<Door>(level).Length > 0, "door C# scripts instantiate");
            // Keep enemies in place during deterministic checks of the player.
            foreach (var enemy in enemies) enemy.StateNode.SetPhysicsProcess(false);
            var ui = Descendants<UI>(_world).Single();
            var healthBar = ui.GetNode<TextureRect>("%HealthIndicator/ProgressBar");
            Check(healthBar.Size.X == 100, "HUD receives initial health signal");
            GameState.Instance.ObtainKey(Door.KeyColor.Blue);
            Check(GameState.Instance.HasKey(Door.KeyColor.Blue), "key pickup stores key");
            Check(ui.GetNode<HBoxContainer>("%KeyContainer").GetChildCount() == 1, "key signal updates HUD");
            GameState.Instance.UseKey(Door.KeyColor.Blue);
            Check(!GameState.Instance.HasKey(Door.KeyColor.Blue), "door use consumes key");
            Check(ui.GetNode<HBoxContainer>("%KeyContainer").GetChildCount() == 0, "consumed key removed from HUD");
            var sword = GD.Load<WeaponData>("res://data/weapons/shortsword.tres");
            var shield = GD.Load<ShieldData>("res://data/shields/buckler.tres");
            var furniture = GD.Load<FurnitureData>("res://data/furniture/barrel.tres");
            await CheckPickup(player, "res://scenes/equipment/pickable_sword.tscn");
            await CheckPickup(player, "res://scenes/equipment/pickable_buckler.tscn");
            await CheckPickup(player, "res://scenes/props/barrel/barrel.tscn");
            player.Equipment.EquipWeapon(sword);
            player.Equipment.EquipShield(shield);
            Check(player.Equipment.HasWeapon() && player.Equipment.HasShield(), "player equips weapon and shield");
            Check(player.Equipment.WeaponData != sword && player.Equipment.ShieldData != shield, "equipment duplicates condition resources");
            Check(Mathf.IsEqualApprox(player.WeaponReachRaycast.TargetPosition.Z, -Mathf.Sqrt(sword.Reach)), "weapon reach restored");
            Check(ui.GetNode<StatIndicator>("%WeaponIndicator").Visible && ui.GetNode<StatIndicator>("%ShieldIndicator").Visible, "equipment signals update HUD");
            int originalCondition = sword.Condition;
            player.Equipment.ApplyWeaponDamage(2);
            Check(player.Equipment.WeaponData.Condition == originalCondition - 2 && sword.Condition == originalCondition, "weapon wear leaves source resource intact");
            player.Equipment.ApplyShieldDamage(shield.MaxCondition + 1);
            Check(!player.Equipment.HasShield() && !ui.GetNode<StatIndicator>("%ShieldIndicator").Visible, "broken shield drops and hides HUD indicator");
            // Exercise every player action state and verify animation handlers are cleaned up.
            player.Equipment.EquipShield(shield);
            foreach (var state in new[] { Player.State.Slashing, Player.State.Kicking, Player.State.Blocking })
            {
                player.SwitchState(state);
                Check(player.CurrentState == state, "player enters " + state);
                player.AnimationPlayer.EmitSignal(AnimationMixer.SignalName.AnimationFinished, "test");
                await Frames();
                Check(player.CurrentState == Player.State.Moving, state + " animation returns to movement");
            }
            player.SwitchState(Player.State.Slashing);
            var oldState = player.StateNode;
            player.SwitchState(Player.State.Blocking);
            Check(!oldState.IsProcessing(), "interrupted state stops processing immediately");
            player.AnimationPlayer.EmitSignal(AnimationMixer.SignalName.AnimationFinished, "test");
            await Frames();
            Check(player.GetChildren().OfType<PlayerState>().Count() == 1, "only one active player state remains");
            player.SwitchState(Player.State.Hurt, new PlayerStateData().SetDamage(1));
            Check(player.Health.CurrentLife == player.Health.MaxLife - 1, "hurt applies player damage");
            Check(healthBar.Size.X < 100, "hurt signal updates health after damage");
            await Wait(0.4);
            Check(!GetTree().Paused && player.CurrentState == Player.State.Moving, "hit stop resumes and hurt state expires");
            var before = player.GlobalPosition;
            Input.ActionPress("forward");
            await Frames(20);
            Input.ActionRelease("forward");
            Check(player.GlobalPosition.DistanceTo(before) > 0.1, "input moves player through physics");
            player.Equipment.EquipFurniture(furniture);
            Check(player.Equipment.HasFurniture() && !player.Equipment.WeaponPlaceholder.Visible, "carrying furniture hides weapon");
            player.Equipment.ThrowFurniture();
            Check(!player.Equipment.HasFurniture() && player.Equipment.WeaponPlaceholder.Visible, "throwing furniture restores weapon");
            Check(Descendants<ThrownItem>(level).Any(t => t.FurnitureData != null), "furniture projectile spawned");
            player.Equipment.ThrowWeapon();
            var thrown = Descendants<ThrownItem>(level).Last(t => t.WeaponData != null && !t.IsBeingDropped);
            Check(!player.Equipment.HasWeapon() && thrown.LinearVelocity.Length() > 0 && thrown.GravityScale == 0, "thrown weapon has configured velocity and gravity");
            // Test enemy reactions with isolated instances positioned away from the dungeon.
            var enemyTest = SpawnEnemy(new Vector3(100, 2, 100));
            enemyTest.TryReceiveHit(player, 1);
            Check(enemyTest.CurrentState == Enemy.State.Blocking, "shielded enemy blocks a hit");
            enemyTest.SwitchState(Enemy.State.Stunned);
            Check(enemyTest.StateNode.CanGetHurt() && enemyTest.StateNode.CanGetStunned(), "stunned enemy permits damage and repeated kick");
            int life = enemyTest.Health.CurrentLife;
            enemyTest.TryReceiveHit(player, 1);
            Check(enemyTest.CurrentState == Enemy.State.Hurt && enemyTest.Health.CurrentLife == life - 1, "stunned enemy receives damage");
            await Wait(0.15);
            enemyTest.SwitchState(Enemy.State.Stunned);
            enemyTest.TryReceiveHit(player, 999);
            await Frames(3);
            Check(enemyTest.CurrentState == Enemy.State.Dying && enemyTest.Health.IsDead(), "fatal enemy damage enters ragdoll death");
            await Wait(3.3);
            Check(enemyTest.CurrentState == Enemy.State.Dead && !enemyTest.StateNode.CanDie(), "ragdoll timer freezes dead enemy");
            var impaled = SpawnEnemy(new Vector3(110, 2, 100));
            impaled.Equipment.DropShield();
            var impalingWeapon = GD.Load<PackedScene>("res://scenes/equipment/thrown_item.tscn").Instantiate<ThrownItem>();
            impalingWeapon.WeaponData = sword;
            impalingWeapon.Position = new Vector3(110, 2, 101);
            level.AddChild(impalingWeapon);
            impaled.Impale(impalingWeapon, Basis.Identity);
            await Frames(3);
            Check(impaled.Health.IsDead() && impaled.CurrentState == Enemy.State.Dying, "thrown weapon impales unshielded enemy");
            var furnitureTarget = SpawnEnemy(new Vector3(120, 2, 100));
            var testItem = GD.Load<PackedScene>("res://scenes/equipment/thrown_item.tscn").Instantiate<ThrownItem>();
            testItem.FurnitureData = furniture;
            testItem.Position = new Vector3(120, 2, 101);
            level.AddChild(testItem);
            furnitureTarget.TryReceiveFurnitureImpact(testItem);
            Check(furnitureTarget.CurrentState == Enemy.State.Stunned && !furnitureTarget.Equipment.HasShield(), "furniture impact knocks off enemy shield");
            testItem.Free();
            await CheckTrap("res://scenes/traps/acid_trap.tscn", new Vector3(150, 2, 100));
            await CheckTrap("res://scenes/traps/spikes_trap.tscn", new Vector3(160, 2, 100));
            var trapTarget = SpawnEnemy(new Vector3(130, 2, 100));
            trapTarget.TakeAcidDamage();
            Check(trapTarget.CurrentState == Enemy.State.Dying, "acid kills enemy");
            var spikeTarget = SpawnEnemy(new Vector3(140, 2, 100));
            var spikes = new SpikesTrap();
            spikeTarget.TakeSpikeDamage(spikes);
            Check(spikeTarget.CurrentState == Enemy.State.Dying, "spikes kill enemy");
            spikes.Free();
            var door = Descendants<Door>(level).First();
            door.Open(player.GlobalTransform);
            await Frames();
            Check(door.GetNode<CollisionShape3D>("%CollisionShape3D").Disabled && !door.GetNode<Node3D>("%Frame").Visible, "opening door disables collision and hides lock");
            var droppedKey = GD.Load<PackedScene>("res://scenes/collectibles/dropped_key/dropped_key.tscn").Instantiate<DroppedKey>();
            droppedKey.Color = Door.KeyColor.Red;
            level.AddChild(droppedKey);
            droppedKey.GetNode<Area3D>("%PlayerDetectionArea").EmitSignal(Area3D.SignalName.BodyEntered, player);
            Check(GameState.Instance.HasKey(Door.KeyColor.Red), "dropped key detection grants key");
            player.TakeAcidDamage();
            Check(player.CurrentState == Player.State.Dying && !player.StateNode.CanGetHurt(), "acid kills player and prevents further hits");
            await Wait(0.7);
            Check(ui.GetNode<ColorRect>("%DeathScreen").Modulate.A > 0.9, "death signal displays overlay");
            for (int i = 0; i < 3; i++)
            {
                var previousPlayer = GameState.Instance.CurrentPlayer;
                GameEvents.Instance.EmitSignal(GameEvents.SignalName.LevelRestarted);
                await Frames(4);
                Check(GameState.Instance.CurrentPlayer != previousPlayer && GameState.Instance.CurrentPlayer.CurrentState == Player.State.Moving, "restart creates fresh player " + i);
                Check(!GameState.Instance.HasKey(Door.KeyColor.Red) && ui.GetNode<HBoxContainer>("%KeyContainer").GetChildCount() == 0, "restart clears keys and HUD " + i);
            }
            _world.QueueFree();
            await Frames(4);
            // Emitting after scene destruction verifies global event subscriptions were removed.
            GameEvents.Instance.EmitSignal(GameEvents.SignalName.PlayerDead);
            GameEvents.Instance.EmitSignal(GameEvents.SignalName.CurrentKeysChanged, (int)Door.KeyColor.Blue);
            GameEvents.Instance.EmitSignal(GameEvents.SignalName.ImpactFelt, (int)GameEvents.ImpactIntensity.Low);
            for (int i = 0; i < 30 && GetTree().Paused; i++) await Wait(0.05);
            Check(!GetTree().Paused, "global services remain valid after level teardown");
            GD.Print($"CONVERSION CHECKS PASSED: {_assertions} assertions");
            GetTree().Quit(0);
        }
        catch (Exception exception)
        {
            GD.PushError("CONVERSION CHECKS FAILED: " + exception);
            GetTree().Paused = false;
            GetTree().Quit(1);
        }
    }
    private async Task CheckPickup(Player player, string path)
    {
        var item = GD.Load<PackedScene>(path).Instantiate<PickableItem>();
        GameState.Instance.CurrentLevel.AddChild(item);
        item.GlobalPosition = player.SelectRaycast.ToGlobal(new Vector3(0, 0, -1));
        // A deterministic collider avoids relying on the dimensions of the decorative model.
        item.GetNode<CollisionShape3D>("%CollisionShape").Shape = new SphereShape3D { Radius = 0.3f };
        await Frames(3);
        player.SelectRaycast.ForceRaycastUpdate();
        await Frames(2);
        Check(player.CurrentPickableFocusedItem == item && player.CanPickupObject(), "raycast selects " + path);
        bool carrying = item.FurnitureData != null;
        Input.ActionPress("use");
        await Frames(3);
        Input.ActionRelease("use");
        Check(player.CurrentState == Player.State.PickingUp, "use input enters pickup state: " + path);
        Check(carrying ? player.Equipment.HasFurniture() : path.Contains("buckler") ? player.Equipment.HasShield() : player.Equipment.HasWeapon(), "pickup equips item: " + path);
        if (carrying)
        {
            Input.ActionPress("action");
            await Frames(3);
            Input.ActionRelease("action");
            Check(!player.Equipment.HasFurniture(), "action input throws carried furniture");
        }
        else
        {
            player.AnimationPlayer.EmitSignal(AnimationMixer.SignalName.AnimationFinished, "pickup");
            await Frames(2);
            Check(player.CurrentState == Player.State.Moving, "pickup animation returns to moving");
        }
        player.SwitchState(Player.State.Moving);
        await Frames(2);
    }
    private async Task CheckTrap(string path, Vector3 position)
    {
        var enemy = SpawnEnemy(position);
        enemy.StateNode.SetPhysicsProcess(false);
        var trap = GD.Load<PackedScene>(path).Instantiate<Area3D>();
        trap.Position = position;
        var shape = trap.GetNode<CollisionShape3D>("CollisionShape3D");
        shape.Position = new Vector3(0, 0.8f, 0);
        shape.Shape = new BoxShape3D { Size = Vector3.One * 2 };
        GameState.Instance.CurrentLevel.AddChild(trap);
        for (int i = 0; i < 60 && !enemy.Health.IsDead(); i++) await Frames(2);
        Check(enemy.Health.IsDead(), "physics overlap triggers trap: " + path);
        trap.QueueFree();
    }
    private Enemy SpawnEnemy(Vector3 position)
    {
        var enemy = GD.Load<PackedScene>("res://scenes/characters/enemies/goblin.tscn").Instantiate<Enemy>();
        enemy.Position = position;
        GameState.Instance.CurrentLevel.AddChild(enemy);
        return enemy;
    }
    private void CheckResources()
    {
        var health = new HealthComponent { MaxLife = 10, CurrentLife = 10 };
        health.TakeDamage(3);
        Check(health.CurrentLife == 7, "health damage");
        health.TakeDamage(100);
        Check(health.IsDead(), "health clamps to zero");
        health.Free();
        var weapon = GD.Load<WeaponData>("res://data/weapons/axe.tres");
        Check(weapon.Name == "Axe" && weapon.Condition == 25 && weapon.DamageMin == 4 && weapon.DamageMax == 5 && weapon.GlbMesh != null, "custom resource exports restored");
        Check(Enumerable.Range(0, 100).All(_ => weapon.GetDamageDealt() is >= 4 and <= 5), "random weapon damage stays in bounds");
        var copy = (WeaponData)weapon.Duplicate();
        copy.DecreaseCondition(100);
        Check(copy.Condition == 0 && weapon.Condition == 25, "condition clamps and duplicate stays independent");
        int sceneCount = 0;
        foreach (var path in System.IO.Directory.EnumerateFiles(ProjectSettings.GlobalizePath("res://"), "*.tscn", System.IO.SearchOption.AllDirectories))
        {
            if (path.Contains("/.godot/") || path.Contains("/tests/")) continue;
            var scene = GD.Load<PackedScene>("res://" + System.IO.Path.GetRelativePath(ProjectSettings.GlobalizePath("res://"), path));
            if (scene == null || !scene.CanInstantiate()) throw new InvalidOperationException("Cannot load scene " + path);
            using var node = scene.Instantiate();
            node.Free();
            sceneCount++;
        }
        Check(sceneCount > 40, $"all {sceneCount} scenes load and instantiate");
    }
}
