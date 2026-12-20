/// <summary>
/// A prop fired by a <see cref="PropCannonEntity"/>. Explodes on contact, damage, use or a wire signal
/// when explosive, and removes itself after its lifetime. Port of the GMod cannon_prop entity.
/// </summary>
/// <remarks>
/// s&box scripts can't implement IDamageable or ICollisionListener, so contact is found by
/// asking the body what it touches each physics step, and damage through the Prop's events.
/// </remarks>
[Title( "#propcannon.bullet" ), Icon( "💥" )]
public sealed class PropCannonBullet : Component, Component.IPressable
{
	/// <summary>
	/// The cannon that fired this. Touching it doesn't count.
	/// </summary>
	[Property] public GameObject Cannon { get; set; }

	/// <summary>
	/// The player credited with the explosion damage.
	/// </summary>
	[Property] public GameObject Attacker { get; set; }

	[Property] public bool Explosive { get; set; }
	[Property] public float ExplosivePower { get; set; } = 10f;
	[Property] public float ExplosiveRadius { get; set; } = 200f;

	/// <summary>
	/// Seconds before the bullet removes itself. Zero keeps it forever.
	/// </summary>
	[Property] public float Lifetime { get; set; }

	/// <summary>
	/// The local axis kept pointing along the velocity when <see cref="AlignStrength"/> is above zero.
	/// </summary>
	[Property] public Vector3 AimAxis { get; set; } = Vector3.Up;

	[Property] public float AlignStrength { get; set; }

	bool _exploded;
	bool _launched = true;
	bool _hooked;
	Vector3 _launchVelocity;
	Vector3 _launchImpulse;
	float _launchMass;
	TimeSince _sinceLaunch;
	Vector3 _lastError;
	readonly List<Collider> _touching = new();

	/// <summary>
	/// Sets the velocity, impulse and mass applied on the first physics step, once the body exists.
	/// </summary>
	public void Launch( Vector3 inheritedVelocity, Vector3 impulse, float mass )
	{
		_launchVelocity = inheritedVelocity;
		_launchImpulse = impulse;
		_launchMass = mass;
		_launched = false;
		_sinceLaunch = 0;
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy ) return;

		HookPropEvents();

		var body = GetComponent<Rigidbody>();

		if ( !_launched )
		{
			if ( !body.IsValid() ) return;

			if ( _launchMass > 0 ) body.MassOverride = _launchMass;
			body.Velocity = _launchVelocity;
			body.ApplyImpulse( _launchImpulse );
			_launched = true;
			_sinceLaunch = 0;
			return;
		}

		// GMod: ENT:BulletTime
		if ( Lifetime > 0 && _sinceLaunch > Lifetime )
		{
			GameObject.Destroy();
			return;
		}

		// GMod: ENT.Touch / ENT.PhysicsCollide - "even a tiny flinch can set it off"
		if ( Explosive && _sinceLaunch > 0.05f && TouchesSomething( body ) )
		{
			Explode();
			return;
		}

		AlignWithVelocity( body );
	}

	/// <summary>
	/// Damage and breaking explode the bullet. GMod: ENT:OnTakeDamage.
	/// </summary>
	void HookPropEvents()
	{
		if ( _hooked ) return;
		_hooked = true;

		var prop = GetComponent<Prop>();
		if ( !prop.IsValid() ) return;

		prop.OnPropTakeDamage += OnPropDamaged;
		prop.OnPropBreak += OnPropBroken;
	}

	void OnPropDamaged( DamageInfo damage ) => TryExplode();

	void OnPropBroken() => TryExplode();

	bool TouchesSomething( Rigidbody body )
	{
		if ( !body.IsValid() ) return false;

		_touching.Clear();
		body.GetTouching( _touching );

		foreach ( var collider in _touching )
		{
			if ( !collider.IsValid() || collider.IsTrigger ) continue;

			var root = collider.GameObject.Root;
			if ( root == GameObject.Root ) continue;
			if ( Cannon.IsValid() && root == Cannon.Root ) continue;

			return true;
		}

		return false;
	}

	/// <summary>
	/// Turns the bullet so its aim axis follows its velocity. GMod: ENT:BulletAlign.
	/// </summary>
	void AlignWithVelocity( Rigidbody body )
	{
		if ( AlignStrength <= 0 || !body.IsValid() || !body.MotionEnabled ) return;

		var dt = Time.Delta;
		if ( dt <= 0 ) return;

		var velocity = body.Velocity;
		if ( velocity.LengthSquared < 1f ) return;

		var aim = WorldRotation * AimAxis;
		var error = velocity.Normal.Cross( aim );
		var torque = (error + (error - _lastError) / dt) * (body.Mass * -AlignStrength);
		body.ApplyTorque( torque );
		_lastError = error;
	}

	/// <summary>
	/// Blows the bullet up and removes it. Safe to call more than once.
	/// </summary>
	[Rpc.Host]
	public void Explode()
	{
		// Set first, or our own blast damage would explode us again
		if ( _exploded || !GameObject.IsValid() ) return;
		_exploded = true;

		Explosion.Spawn( new ExplosionEvent
		{
			Source = GameObject,
			Attacker = Attacker,
			Position = WorldPosition,
			Rotation = WorldRotation,
			Radius = ExplosiveRadius,
			Damage = ExplosivePower,
			ForceScale = 1f
		} );

		GameObject.Destroy();
	}

	void TryExplode()
	{
		if ( Explosive && !_exploded ) Explode();
	}

	[SignalInput( Id = "Explode", Default = true ), Title( "#propcannon.signal.explode" )]
	public void ExplodeSignal() => Explode();

	// Pressing use on an explosive bullet sets it off. GMod: ENT.Use
	public bool Press( IPressable.Event e )
	{
		if ( !Explosive ) return false;
		Explode();
		return true;
	}

	public bool CanPress( IPressable.Event e ) => Explosive;
}
