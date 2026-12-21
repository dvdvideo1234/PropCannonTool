using Sandbox.UI;

/// <summary>
/// A physics cannon that fires props. Port of the GMod gmod_propcannon entity.
/// Controlled by its bound keys (the old numpad keys) or by wires (the old Wiremod ports).
/// </summary>
[Title( "#propcannon.entity" ), Icon( "🎯" )]
public sealed class PropCannonEntity : Component, IPlayerControllable
{
	/// <summary>
	/// Lets the cannon's creator use the keys without sitting in a seat.
	/// </summary>
	public bool HasCreatorInput => AutoFire.UsesCreator || FireOnce.UsesCreator;

	// ---------------------------------------------------------------- settings

	[Property, ClientEditable, Range( 0, 500000 ), Step( 1000 ), Title( "#propcannon.setting.force" ), Description( "#propcannon.setting.force.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public float FireForce { get; set; } = 150000f;

	[Property, ClientEditable, Range( 0, 50 ), Step( 0.05f ), Title( "#propcannon.setting.delay" ), Description( "#propcannon.setting.delay.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public float FireDelay { get; set; } = 0.5f;

	[Property, ClientEditable, Range( 0, 2 ), Step( 0.05f ), Title( "#propcannon.setting.recoil" ), Description( "#propcannon.setting.recoil.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public float RecoilAmount { get; set; } = 1f;

	[Property, ClientEditable, Title( "#propcannon.setting.direction" ), Description( "#propcannon.setting.direction.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public Vector3 FireDirection { get; set; } = Vector3.Up;

	[Property, ClientEditable, Range( 0, 180 ), Step( 1 ), Title( "#propcannon.setting.spread_x" ), Description( "#propcannon.setting.spread_x.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public float SpreadX { get; set; } = 0f;

	[Property, ClientEditable, Range( 0, 180 ), Step( 1 ), Title( "#propcannon.setting.spread_y" ), Description( "#propcannon.setting.spread_y.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public float SpreadY { get; set; } = 0f;

	[Property, ClientEditable, ResourceSelect( Extension = "prefab", Popup = true ), Title( "#propcannon.setting.effect" ), Description( "#propcannon.setting.effect.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public string FireEffect { get; set; } = "prefabs/weapon_effects/shotgun_muzzleflash.prefab";

	/// <summary>
	/// The sound played when the cannon fires. In GMod the "Explosion" effect played its own sound;
	/// s&box effects mostly don't, so the sound is its own setting.
	/// </summary>
	[Property, ClientEditable, ResourceSelect( Extension = "sound", Popup = true ), Title( "#propcannon.setting.sound" ), Description( "#propcannon.setting.sound.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public string FireSound { get; set; } = "weapons/rpg/sounds/rpg_shoot.sound";

	[Property, ClientEditable, ResourceSelect( Extension = "pcammo" ), Title( "#propcannon.setting.ammo_body" ), Description( "#propcannon.setting.ammo_body.description" ), Group( "#propcannon.group.ammo" ), Order( 1 )]
	public string AmmoBody { get; set; } = "propcannon/ammo/watermelon.pcammo";

	[Property, ClientEditable, Title( "#propcannon.setting.ammo_model" ), Description( "#propcannon.setting.ammo_model.description" ), Group( "#propcannon.group.ammo" ), Order( 1 )]
	public string AmmoModel { get; set; } = "";

	[Property, ClientEditable, ResourceSelect( Extension = "prefab", Popup = true ), Title( "#propcannon.setting.ammo_prefab" ), Description( "#propcannon.setting.ammo_prefab.description" ), Group( "#propcannon.group.ammo" ), Order( 1 )]
	public string AmmoPrefab { get; set; }

	[Property, ClientEditable, Range( 0, 50000 ), Step( 1 ), Title( "#propcannon.setting.ammo_mass" ), Description( "#propcannon.setting.ammo_mass.description" ), Group( "#propcannon.group.ammo" ), Order( 1 )]
	public float AmmoMass { get; set; } = 120f;

	[Property, ClientEditable, Range( 0, 30 ), Step( 0.1f ), Title( "#propcannon.setting.kill_delay" ), Description( "#propcannon.setting.kill_delay.description" ), Group( "#propcannon.group.ammo" ), Order( 1 )]
	public float KillDelay { get; set; } = 5f;

	[Property, ClientEditable, Title( "#propcannon.setting.explosive" ), Description( "#propcannon.setting.explosive.description" ), Group( "#propcannon.group.explosive" ), Order( 2 )]
	public bool Explosive { get; set; } = true;

	[Property, ClientEditable, Range( 0, 200 ), Step( 1 ), Title( "#propcannon.setting.explosive_power" ), Description( "#propcannon.setting.explosive_power.description" ), Group( "#propcannon.group.explosive" ), Order( 2 )]
	public float ExplosivePower { get; set; } = 10f;

	[Property, ClientEditable, Range( 0, 500 ), Step( 1 ), Title( "#propcannon.setting.explosive_radius" ), Description( "#propcannon.setting.explosive_radius.description" ), Group( "#propcannon.group.explosive" ), Order( 2 )]
	public float ExplosiveRadius { get; set; } = 200f;

	/// <summary>
	/// Toggles auto fire when pressed. The old "Autofire toggle" numpad key.
	/// </summary>
	[Property, ClientEditable, Title( "#propcannon.setting.autofire" ), Description( "#propcannon.setting.autofire.description" ), Group( "#tool.setting.group.inputs" ), Order( 3 )]
	public ClientInput AutoFire { get; set; }

	/// <summary>
	/// Fires one bullet when pressed. The old "Single shot" numpad key.
	/// </summary>
	[Property, ClientEditable, Title( "#propcannon.setting.fireonce" ), Description( "#propcannon.setting.fireonce.description" ), Group( "#tool.setting.group.inputs" ), Order( 3 )]
	public ClientInput FireOnce { get; set; }

	// ---------------------------------------------------------------- wire outputs

	[Property, Sync( SyncFlags.FromHost ), Hide, SignalOutput.Bool, Title( "#propcannon.signal.ready" )]
	public SignalOutput ReadyToFire { get; set; } = new();

	[Property, Sync( SyncFlags.FromHost ), Hide, SignalOutput( Default = true ), Title( "#propcannon.signal.fired" )]
	public SignalOutput Fired { get; set; } = new();

	[Property, Sync( SyncFlags.FromHost ), Hide, SignalOutput.Bool, Title( "#propcannon.signal.autofiring" )]
	public SignalOutput AutoFiring { get; set; } = new();

	// ---------------------------------------------------------------- state

	/// <summary>
	/// Whether the key toggle has turned auto fire on.
	/// </summary>
	public bool IsAutoFiring { get; private set; }

	/// <summary>
	/// Whether a wire is holding auto fire on.
	/// </summary>
	bool _signalAutoFire;

	float _nextFireTime;
	readonly List<GameObject> _bullets = new();

	/// <summary>
	/// Firing effects still playing on this client. Removed with the cannon.
	/// </summary>
	readonly List<GameObject> _effects = new();
	readonly List<float> _effectTimes = new();

	/// <summary>
	/// Seconds before a firing effect that doesn't clean itself up is removed.
	/// </summary>
	const float EffectLifetime = 3f;

	// Wire overrides. Used only while set to a valid value, like the GMod wire inputs.
	float _wireForce, _wireDelay, _wireMass, _wireKillDelay, _wireRecoil, _wirePower, _wireRadius;

	string _loadedAmmoPath, _loadedPrefabPath;
	Model _ammoModel;
	GameObject _ammoPrefab;

	public bool CanFire => Time.Now >= _nextFireTime;

	// ---------------------------------------------------------------- input

	public void OnControl()
	{
		if ( AutoFire.Pressed() ) SetAutoFire( !IsAutoFiring );
		if ( FireOnce.Pressed() ) Fire();
	}

	public void SetAutoFire( bool enabled )
	{
		IsAutoFiring = enabled;
		if ( enabled ) _nextFireTime = MathF.Min( _nextFireTime, Time.Now );
	}

	[SignalInput( Id = "FireOnce", Default = true ), Title( "#propcannon.signal.fireonce" )]
	public void FireOnceSignal() => Fire();

	[SignalInput( Id = "AutoFire" ), Title( "#propcannon.signal.autofire" )]
	public void AutoFireSignal( bool on ) => _signalAutoFire = on;

	[SignalInput.Analog( Id = "FireForce" ), Title( "#propcannon.setting.force" )]
	public void FireForceSignal( float value ) => _wireForce = value;

	[SignalInput.Analog( Id = "FireDelay" ), Title( "#propcannon.setting.delay" )]
	public void FireDelaySignal( float value ) => _wireDelay = value;

	[SignalInput.Analog( Id = "FireMass" ), Title( "#propcannon.setting.ammo_mass" )]
	public void FireMassSignal( float value ) => _wireMass = value;

	[SignalInput.Analog( Id = "KillDelay" ), Title( "#propcannon.setting.kill_delay" )]
	public void KillDelaySignal( float value ) => _wireKillDelay = value;

	[SignalInput.Analog( Id = "RecoilAmount" ), Title( "#propcannon.setting.recoil" )]
	public void RecoilSignal( float value ) => _wireRecoil = value;

	[SignalInput.Analog( Id = "ExplosivePower" ), Title( "#propcannon.setting.explosive_power" )]
	public void ExplosivePowerSignal( float value ) => _wirePower = value;

	[SignalInput.Analog( Id = "ExplosiveRadius" ), Title( "#propcannon.setting.explosive_radius" )]
	public void ExplosiveRadiusSignal( float value ) => _wireRadius = value;

	// ---------------------------------------------------------------- simulation

	protected override void OnFixedUpdate()
	{
		if ( IsProxy ) return;

		ReloadAmmoIfChanged();

		var ready = CanFire;
		ReadyToFire.Emit( this, ready );
		AutoFiring.Emit( this, IsAutoFiring || _signalAutoFire );

		if ( ready && (IsAutoFiring || _signalAutoFire) )
			Fire();
	}

	protected override void OnDestroy()
	{
		// Effects are local to each client, so every client clears its own
		foreach ( var effect in _effects )
		{
			if ( effect.IsValid() ) effect.Destroy();
		}

		_effects.Clear();
		_effectTimes.Clear();

		if ( IsProxy ) return;

		// GMod: DeleteOnRemove. Removing the cannon removes its bullets.
		foreach ( var bullet in _bullets )
		{
			if ( bullet.IsValid() ) bullet.Destroy();
		}

		_bullets.Clear();
	}

	void ReloadAmmoIfChanged()
	{
		var ammoKey = AmmoBody + "|" + AmmoModel;
		if ( _loadedAmmoPath != ammoKey )
		{
			_loadedAmmoPath = ammoKey;
			_ = LoadAmmoModel( ammoKey, AmmoBody, AmmoModel );
		}

		if ( _loadedPrefabPath != AmmoPrefab )
		{
			_loadedPrefabPath = AmmoPrefab;
			_ammoPrefab = string.IsNullOrWhiteSpace( AmmoPrefab ) ? null : GameObject.GetPrefab( AmmoPrefab );
		}
	}

	async Task LoadAmmoModel( string key, string body, string custom )
	{
		var model = await PropCannonConfig.ResolveAmmoModelAsync( body, custom );
		if ( _loadedAmmoPath == key ) _ammoModel = model;
	}

	/// <summary>
	/// The wire value when it is valid, otherwise the cannon's own setting, clamped to the server limit.
	/// </summary>
	static float Pick( float wire, bool wireValid, float setting, float max )
	{
		var value = wireValid ? wire : setting;
		return value.Clamp( 0f, max );
	}

	/// <summary>
	/// The fire direction in local space, always one unit long.
	/// </summary>
	public Vector3 LocalFireDirection => FireDirection.LengthSquared > 0.0001f ? FireDirection.Normal : Vector3.Up;

	/// <summary>
	/// The local up axis used for spread and the HUD. GMod: PCannonLib.GetUp.
	/// </summary>
	public Vector3 LocalFireUp
	{
		get
		{
			var fwd = LocalFireDirection;

			// The basis axis least lined up with the fire direction
			var best = Vector3.Forward;
			var bestDot = MathF.Abs( Vector3.Forward.Dot( fwd ) );
			var leftDot = MathF.Abs( Vector3.Left.Dot( fwd ) );
			if ( leftDot <= bestDot ) { bestDot = leftDot; best = Vector3.Left; }
			var upDot = MathF.Abs( Vector3.Up.Dot( fwd ) );
			if ( upDot <= bestDot ) { best = Vector3.Up; }

			var side = fwd.Cross( best );
			return side.Cross( fwd ).Normal;
		}
	}

	/// <summary>
	/// The world-space centre of the cannon's model.
	/// </summary>
	public Vector3 WorldCenter => WorldTransform.PointToWorld( PropCannonConfig.GetModelBounds( GameObject ).Center );

	// The point bullets leave from, and the fire direction without spread, in world space.
	public Vector3 MuzzleDirection => WorldRotation * LocalFireDirection;

	public Vector3 MuzzleUp => WorldRotation * LocalFireUp;

	public Vector3 MuzzlePosition
	{
		get
		{
			var radius = PropCannonConfig.BoundingRadius( PropCannonConfig.GetModelBounds( GameObject ) ) * PropCannonConfig.RadiusMargin;
			return WorldCenter + MuzzleDirection * radius;
		}
	}

	/// <summary>
	/// The world fire direction with random spread applied. GMod: ENT:GetFireDirection.
	/// </summary>
	Vector3 GetSpreadDirection()
	{
		var rot = WorldRotation * Rotation.LookAt( LocalFireDirection, LocalFireUp );

		if ( SpreadX > 0 || SpreadY > 0 )
		{
			var up = rot.Up;
			var right = rot.Right;
			rot = Rotation.FromAxis( up, SpreadX * (Game.Random.Float() - 0.5f) ) * rot;
			rot = Rotation.FromAxis( right, SpreadY * (Game.Random.Float() - 0.5f) ) * rot;
		}

		return rot.Forward;
	}

	/// <summary>
	/// Fires one bullet if the cannon is ready. Host only.
	/// </summary>
	public void Fire()
	{
		if ( IsProxy || !CanFire ) return;

		var delay = Pick( _wireDelay, _wireDelay > 0, FireDelay, PropCannonConfig.MaxFireDelay );
		_nextFireTime = Time.Now + delay;

		// The ammo may still be loading, or the path may be bad
		var prefab = _ammoPrefab;
		var model = _ammoModel;
		if ( prefab is null && model is null ) return;

		var force = Pick( _wireForce, _wireForce > 0, FireForce, PropCannonConfig.MaxFireForce );
		var mass = Pick( _wireMass, _wireMass > 0, AmmoMass, PropCannonConfig.MaxFireMass );
		var killDelay = Pick( _wireKillDelay, _wireKillDelay > 0, KillDelay, PropCannonConfig.MaxKillDelay );
		var recoil = Pick( _wireRecoil, _wireRecoil > 0, RecoilAmount, PropCannonConfig.MaxRecoil );
		var power = Pick( _wirePower, _wirePower > 0, ExplosivePower, PropCannonConfig.MaxExplosivePower );
		var radius = Pick( _wireRadius, _wireRadius > 0, ExplosiveRadius, PropCannonConfig.MaxExplosiveRadius );

		var dir = GetSpreadDirection();
		var center = WorldCenter;

		// Build the bullet disabled, so it can be placed before physics starts
		GameObject go;
		BBox bounds;

		if ( prefab is not null )
		{
			go = prefab.Clone( new Transform(), null, false );
			if ( !go.IsValid() ) return;
			bounds = PropCannonConfig.GetModelBounds( go );
		}
		else
		{
			go = new GameObject( false, "cannon_prop" );
			var prop = go.AddComponent<Prop>();
			prop.Model = model;
			bounds = model.Bounds;

			// Models without physics get a box, like the spawn menu does
			if ( (model.Physics?.Parts?.Count ?? 0) == 0 )
			{
				var collider = go.AddComponent<BoxCollider>();
				collider.Scale = PropCannonConfig.SafeSize( bounds.Size );
				collider.Center = bounds.Center;
				go.AddComponent<Rigidbody>();
			}
		}

		go.Tags.Add( "removable" );

		// Orient and place it just outside the cannon. GMod: ENT:BulletAng and ENT:BulletPos
		var settings = go.GetComponent<PropCannonAmmoSettings>( true );
		var aim = settings.IsValid() && settings.AimAxis.LengthSquared > 0.0001f ? settings.AimAxis.Normal : Vector3.Up;
		var rot = PropCannonConfig.AlignAxis( aim, dir );

		var cannonRadius = PropCannonConfig.BoundingRadius( PropCannonConfig.GetModelBounds( GameObject ) ) * PropCannonConfig.RadiusMargin;
		var bulletRadius = PropCannonConfig.BoundingRadius( bounds ) * PropCannonConfig.RadiusMargin;
		var pos = center + dir * (cannonRadius + bulletRadius) - rot * bounds.Center;
		go.WorldTransform = new Transform( pos, rot );

		// Explosion, lifetime and alignment behaviour. GMod: cannon_prop
		var bullet = go.GetOrAddComponent<PropCannonBullet>();
		bullet.Cannon = GameObject;
		bullet.Explosive = Explosive;
		bullet.ExplosivePower = power;
		bullet.ExplosiveRadius = radius;
		bullet.Lifetime = killDelay;
		bullet.AimAxis = aim;
		bullet.AlignStrength = GetAlignStrength( settings );

		var owner = GetComponent<Ownable>()?.Owner;
		bullet.Attacker = PropCannonConfig.FindPlayerObject( Scene, owner );
		if ( owner is not null ) Ownable.Set( go, owner );

		// Speed comes from the impulse, plus the cannon's own movement
		var body = GetComponent<Rigidbody>();
		var cannonVelocity = body.IsValid() ? body.Velocity : Vector3.Zero;
		bullet.Launch( cannonVelocity, dir * force, mass );

		go.NetworkSpawn( true, null );

		for ( var i = _bullets.Count - 1; i >= 0; i-- )
		{
			if ( !_bullets[i].IsValid() ) _bullets.RemoveAt( i );
		}
		_bullets.Add( go );

		// Recoil pushes the cannon back
		if ( recoil > 0 && body.IsValid() && body.MotionEnabled )
			body.ApplyImpulse( dir * (-force * recoil) );

		if ( !string.IsNullOrEmpty( FireEffect ) && FireEffect != "none" )
			PlayFireEffect( FireEffect, center + dir * cannonRadius, Rotation.LookAt( dir ) );

		if ( !string.IsNullOrEmpty( FireSound ) && FireSound != "none" )
			PlayFireSound( FireSound, center + dir * cannonRadius );

		Fired.Emit( this );
	}

	float GetAlignStrength( PropCannonAmmoSettings settings )
	{
		var server = PropCannonConfig.AlignVelocity;
		if ( server <= 0 ) return 0f;
		if ( !settings.IsValid() ) return server;
		if ( !settings.EnableAlign ) return 0f;
		return settings.AlignOverride > 0 ? settings.AlignOverride.Clamp( 0f, 50f ) : server;
	}

	/// <summary>
	/// Plays the firing sound on every client.
	/// </summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	void PlayFireSound( string path, Vector3 position )
	{
		Sound.Play( path, position );
	}

	/// <summary>
	/// Plays the firing effect on every client, as a local object the cannon removes after EffectLifetime.
	/// </summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	void PlayFireEffect( string path, Vector3 position, Rotation rotation )
	{
		var prefab = GameObject.GetPrefab( path );
		if ( prefab is null ) return;

		// Cloned disabled so it can be made local first: effects are played on every client,
		// so a networked copy would duplicate them
		var effect = prefab.Clone( new Transform( position, rotation ), null, false );
		if ( !effect.IsValid() ) return;

		effect.NetworkMode = NetworkMode.Never;

		// Play once: effects made for other things (like the balloon pop) can loop
		foreach ( var emitter in effect.GetComponentsInChildren<ParticleEmitter>( true ) )
			emitter.Loop = false;

		effect.Enabled = true;

		// Some effects (like the balloon pop) loop forever and are normally removed by their
		// owner, so the cannon removes every effect itself after a fixed time
		_effects.Add( effect );
		_effectTimes.Add( Time.Now + EffectLifetime );
	}

	/// <summary>
	/// Removes firing effects that have played long enough. Runs on every client.
	/// </summary>
	protected override void OnUpdate()
	{
		for ( var i = _effects.Count - 1; i >= 0; i-- )
		{
			var effect = _effects[i];
			if ( effect.IsValid() && Time.Now < _effectTimes[i] ) continue;

			if ( effect.IsValid() ) effect.Destroy();
			_effects.RemoveAt( i );
			_effectTimes.RemoveAt( i );
		}
	}
}
