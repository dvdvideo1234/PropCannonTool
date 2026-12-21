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
	TimeSince _sinceSpawn;
	Vector3 _lastError;
	Vector3 _lastVelocity;
	bool _hasLastVelocity;

	/// <summary>
	/// A change in speed (units per second) within one physics step larger than this counts as a hit.
	/// Gravity alone changes it by about 13 per step, a real impact by hundreds.
	/// </summary>
	const float ImpactSpeedChange = 80f;

	/// <summary>
	/// The physics bodies of the bullet. One for a simple prop; one per part for a model with
	/// several physics parts (like the toilet and its lid), which Prop gives a ModelPhysics.
	/// </summary>
	readonly List<Rigidbody> _bodies = new();

	/// <summary>
	/// Seconds to wait for physics bodies before the bullet counts as launched anyway, so its
	/// lifetime still runs and it can't hang in the air forever.
	/// </summary>
	const float LaunchTimeout = 1f;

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
		_sinceSpawn = 0;
	}

	/// <summary>
	/// Finds the bullet's bodies: its own Rigidbody, or every part body of a ModelPhysics.
	/// </summary>
	void FindBodies()
	{
		_bodies.Clear();

		var single = GetComponent<Rigidbody>();
		if ( single.IsValid() )
		{
			_bodies.Add( single );
			return;
		}

		var physics = GetComponent<ModelPhysics>();
		if ( !physics.IsValid() || physics.Bodies is null ) return;

		foreach ( var part in physics.Bodies )
		{
			if ( part.Component.IsValid() ) _bodies.Add( part.Component );
		}
	}

	/// <summary>
	/// Sets mass and velocity on every body. The impulse and mass are shared out by each part's
	/// own mass, so all parts leave with the same speed.
	/// </summary>
	void ApplyLaunch()
	{
		var total = 0f;
		foreach ( var body in _bodies ) total += MathF.Max( body.Mass, 0.001f );

		foreach ( var body in _bodies )
		{
			var share = MathF.Max( body.Mass, 0.001f ) / total;
			if ( _launchMass > 0 ) body.MassOverride = _launchMass * share;
			body.Velocity = _launchVelocity;
			body.ApplyImpulse( _launchImpulse * share );
		}
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy ) return;

		HookPropEvents();

		if ( !_launched )
		{
			FindBodies();

			if ( _bodies.Count == 0 )
			{
				// No physics yet: keep waiting a little, then give up so the lifetime runs
				if ( _sinceSpawn < LaunchTimeout ) return;
			}
			else
			{
				ApplyLaunch();
			}

			_launched = true;
			_sinceLaunch = 0;
			_hasLastVelocity = false;
			return;
		}

		// Parts can be removed (broken off), so look again each step
		FindBodies();
		var body = _bodies.Count > 0 ? _bodies[0] : null;

		// GMod: ENT:BulletTime
		if ( Lifetime > 0 && _sinceLaunch > Lifetime )
		{
			GameObject.Destroy();
			return;
		}

		// GMod: ENT.Touch / ENT.PhysicsCollide - "even a tiny flinch can set it off"
		if ( Explosive && _sinceLaunch > 0.05f && HitSomething( body ) )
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

	/// <summary>
	/// Did the bullet hit something this step? Scripts can't listen for collisions
	/// (ICollisionListener), and Rigidbody.GetTouching only reports triggers, so a hit is
	/// found by a sudden change in velocity: the bullet was stopped or knocked aside.
	/// That covers the ground, walls, props, and blasts from other bullets.
	/// </summary>
	bool HitSomething( Rigidbody body )
	{
		if ( !body.IsValid() ) return false;

		var velocity = body.Velocity;

		if ( !_hasLastVelocity )
		{
			_lastVelocity = velocity;
			_hasLastVelocity = true;
			return false;
		}

		var change = (velocity - _lastVelocity).Length;
		_lastVelocity = velocity;
		return change > ImpactSpeedChange;
	}

	/// <summary>
	/// Turns the bullet so its aim axis follows its velocity. GMod: ENT:BulletAlign.
	/// For a bullet with several parts, only the first part is turned.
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
