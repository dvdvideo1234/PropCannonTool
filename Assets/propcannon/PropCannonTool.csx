using Sandbox.UI;

/// <summary>
/// Places prop cannons and changes their settings. Port of the GMod "propcannon" STOOL.
/// </summary>
[Title( "#propcannon.name" )]
[Icon( "🎯" )]
[ClassName( "propcannontool" )]
[Group( "#tool.group.building" )]
public sealed class PropCannonTool : ToolMode
{
	public override bool UseSnapGrid => true;

	public override string Description => "#propcannon.hint.description";

	// Same names and types as the entity's ClientEditable properties, so the base class
	// copies them across on place, update and copy.

	[Property, ResourceSelect( Extension = "pccannon" ), Title( "#propcannon.setting.cannon_body" ), Description( "#propcannon.setting.cannon_body.description" ), Group( "#propcannon.group.cannon" ), Order( -1 )]
	public string CannonBody { get; set; } = "propcannon/cannons/oildrum.pccannon";

	[Property, Title( "#propcannon.setting.cannon_model" ), Description( "#propcannon.setting.cannon_model.description" ), Group( "#propcannon.group.cannon" ), Order( -1 )]
	public string CannonModel { get; set; } = "";

	/// <summary>
	/// Length of the drawn fire direction axis. Zero hides it. GMod: axis_size.
	/// </summary>
	[Property, Range( 0, 100 ), Step( 1 ), Title( "#propcannon.setting.axis_size" ), Description( "#propcannon.setting.axis_size.description" ), Group( "#propcannon.group.cannon" ), Order( -1 )]
	public float AxisSize { get; set; } = 24f;

	[Property, Range( 0, 500000 ), Step( 1000 ), Title( "#propcannon.setting.force" ), Description( "#propcannon.setting.force.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public float FireForce { get; set; } = 150000f;

	[Property, Range( 0, 50 ), Step( 0.05f ), Title( "#propcannon.setting.delay" ), Description( "#propcannon.setting.delay.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public float FireDelay { get; set; } = 0.5f;

	[Property, Range( 0, 2 ), Step( 0.05f ), Title( "#propcannon.setting.recoil" ), Description( "#propcannon.setting.recoil.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public float RecoilAmount { get; set; } = 1f;

	[Property, Title( "#propcannon.setting.direction" ), Description( "#propcannon.setting.direction.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public Vector3 FireDirection { get; set; } = Vector3.Up;

	[Property, Range( 0, 180 ), Step( 1 ), Title( "#propcannon.setting.spread_x" ), Description( "#propcannon.setting.spread_x.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public float SpreadX { get; set; } = 0f;

	[Property, Range( 0, 180 ), Step( 1 ), Title( "#propcannon.setting.spread_y" ), Description( "#propcannon.setting.spread_y.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public float SpreadY { get; set; } = 0f;

	[Property, ResourceSelect( Extension = "prefab", Popup = true ), Title( "#propcannon.setting.effect" ), Description( "#propcannon.setting.effect.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public string FireEffect { get; set; } = "prefabs/weapon_effects/shotgun_muzzleflash.prefab";

	[Property, ResourceSelect( Extension = "sound", Popup = true ), Title( "#propcannon.setting.sound" ), Description( "#propcannon.setting.sound.description" ), Group( "#propcannon.group.firing" ), Order( 0 )]
	public string FireSound { get; set; } = "weapons/rpg/sounds/rpg_shoot.sound";

	[Property, ResourceSelect( Extension = "pcammo" ), Title( "#propcannon.setting.ammo_body" ), Description( "#propcannon.setting.ammo_body.description" ), Group( "#propcannon.group.ammo" ), Order( 1 )]
	public string AmmoBody { get; set; } = "propcannon/ammo/watermelon.pcammo";

	[Property, Title( "#propcannon.setting.ammo_model" ), Description( "#propcannon.setting.ammo_model.description" ), Group( "#propcannon.group.ammo" ), Order( 1 )]
	public string AmmoModel { get; set; } = "";

	[Property, ResourceSelect( Extension = "prefab", Popup = true ), Title( "#propcannon.setting.ammo_prefab" ), Description( "#propcannon.setting.ammo_prefab.description" ), Group( "#propcannon.group.ammo" ), Order( 1 )]
	public string AmmoPrefab { get; set; }

	[Property, Range( 0, 50000 ), Step( 1 ), Title( "#propcannon.setting.ammo_mass" ), Description( "#propcannon.setting.ammo_mass.description" ), Group( "#propcannon.group.ammo" ), Order( 1 )]
	public float AmmoMass { get; set; } = 120f;

	[Property, Range( 0, 30 ), Step( 0.1f ), Title( "#propcannon.setting.kill_delay" ), Description( "#propcannon.setting.kill_delay.description" ), Group( "#propcannon.group.ammo" ), Order( 1 )]
	public float KillDelay { get; set; } = 5f;

	[Property, Title( "#propcannon.setting.explosive" ), Description( "#propcannon.setting.explosive.description" ), Group( "#propcannon.group.explosive" ), Order( 2 )]
	public bool Explosive { get; set; } = true;

	[Property, Range( 0, 200 ), Step( 1 ), Title( "#propcannon.setting.explosive_power" ), Description( "#propcannon.setting.explosive_power.description" ), Group( "#propcannon.group.explosive" ), Order( 2 )]
	public float ExplosivePower { get; set; } = 10f;

	[Property, Range( 0, 500 ), Step( 1 ), Title( "#propcannon.setting.explosive_radius" ), Description( "#propcannon.setting.explosive_radius.description" ), Group( "#propcannon.group.explosive" ), Order( 2 )]
	public float ExplosiveRadius { get; set; } = 200f;

	[Property, Title( "#propcannon.setting.autofire" ), Description( "#propcannon.setting.autofire.description" ), Group( "#tool.setting.group.inputs" ), Order( 3 )]
	public ClientInput AutoFire { get; set; }

	[Property, Title( "#propcannon.setting.fireonce" ), Description( "#propcannon.setting.fireonce.description" ), Group( "#tool.setting.group.inputs" ), Order( 3 )]
	public ClientInput FireOnce { get; set; }

	// Models for the preview, loaded in the background
	string _previewPath;
	Model _previewModel;

	/// <summary>
	/// The cannon under the crosshair, unless Shift is held to place a new one.
	/// </summary>
	PropCannonEntity _hovered;

	protected override void OnStart()
	{
		base.OnStart();

		RegisterAction( ToolInput.Primary, () => _hovered.IsValid() ? "#tool.hint.update_settings" : "#propcannon.hint.place", OnPlace );
		RegisterAction( ToolInput.Secondary, () => _hovered.IsValid() ? "#tool.hint.copy_settings" : Input.Down( "run" ) ? "#propcannon.hint.pick_cannon" : "#propcannon.hint.pick_ammo", OnSecondary );
		RegisterAction( ToolInput.Reload, () => "#propcannon.hint.remove", OnRemove );
	}

	static PropCannonEntity FindCannon( GameObject go ) => go.IsValid() ? go.GetComponentInParent<PropCannonEntity>( true ) : null;

	// The grid choices last frame. Picking a new one in a grid clears the custom model
	// (and for ammo the prefab), so the grid choice is used.
	string _lastCannonBody, _lastAmmoBody;

	void ClearCustomOnGridPick()
	{
		// Settings saved by older versions can point at Thruster files
		CannonBody = PropCannonConfig.ValidDefinition( CannonBody, ".pccannon", PropCannonConfig.DefaultBody );
		AmmoBody = PropCannonConfig.ValidDefinition( AmmoBody, ".pcammo", PropCannonConfig.DefaultAmmo );

		if ( _lastCannonBody is not null && _lastCannonBody != CannonBody ) CannonModel = "";
		if ( _lastAmmoBody is not null && _lastAmmoBody != AmmoBody )
		{
			AmmoModel = "";
			AmmoPrefab = null;
		}
		_lastCannonBody = CannonBody;
		_lastAmmoBody = AmmoBody;
	}

	public override void OnControl()
	{
		ClearCustomOnGridPick();

		var point = TraceSelect();
		_hovered = Input.Down( "run" ) ? null : FindCannon( point.GameObject );

		base.OnControl();

		if ( _hovered.IsValid() ) DrawHoveredPreview( _hovered );
		else if ( point.IsValid() ) DrawPlacementPreview( point );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		_hovered = null;
	}

	// ---------------------------------------------------------------- left click: place or update

	void OnPlace()
	{
		var select = TraceSelect();
		if ( !select.IsValid() || select.IsPlayer ) return;

		var model = GetPreviewModel();
		if ( model is null ) return;

		Spawn( select, CannonBody, CannonModel, GetPlacementTransform( select, model ), WriteConfiguration<PropCannonEntity>(), Input.Down( "run" ) );
		ShootEffects( select );
	}

	/// <summary>
	/// Stands the cannon on the surface with its up axis along the normal. GMod: pitch + 90 and OBBMins.
	/// </summary>
	static Transform GetPlacementTransform( SelectionPoint select, Model model )
	{
		var hit = select.WorldTransform();
		var rotation = hit.Rotation * new Angles( 90, 0, 0 );
		var position = hit.Position - rotation.Up * model.Bounds.Mins.z;
		return new Transform( position, rotation );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Spawn( SelectionPoint point, string cannonBody, string cannonModel, Transform tx, string configuration, bool forceNew )
	{
		if ( !point.IsValid() || point.IsPlayer || !CanTarget( point ) ) return;

		// Clicking an existing cannon updates its settings. GMod: trEnt:Setup(...)
		var existing = forceNew ? null : FindCannon( point.GameObject );
		if ( existing.IsValid() )
		{
			if ( !CanTarget( existing.GameObject ) || !FireToolAction( ToolInput.Primary, updatingExisting: true ) ) return;
			ApplyConfiguration( existing, configuration );
			existing.GameObject.Network.Refresh();
			FirePostToolAction( ToolInput.Primary );
			return;
		}

		if ( !FireToolAction( ToolInput.Primary ) ) return;

		var caller = Rpc.Caller;
		if ( !UnderCannonLimit( caller ) ) return;

		_ = SpawnNew( point, cannonBody, cannonModel, tx, configuration );
	}

	/// <summary>
	/// Host side: loads the model (it may come from the cloud) and builds the cannon.
	/// </summary>
	async Task SpawnNew( SelectionPoint point, string cannonBody, string cannonModel, Transform tx, string configuration )
	{
		var model = await PropCannonConfig.ResolveBodyModelAsync( cannonBody, cannonModel );
		if ( model is null || !point.IsValid() ) return;

		var go = new GameObject( false, "prop_cannon" );
		go.Tags.Add( "removable" );
		go.WorldTransform = tx;

		var prop = go.AddComponent<Prop>();
		prop.Model = model;

		if ( (model.Physics?.Parts?.Count ?? 0) == 0 )
		{
			var collider = go.AddComponent<BoxCollider>();
			collider.Scale = PropCannonConfig.SafeSize( model.Bounds.Size );
			collider.Center = model.Bounds.Center;
			go.AddComponent<Rigidbody>();
		}

		var cannon = go.AddComponent<PropCannonEntity>();
		ApplyConfiguration( cannon, configuration );

		// GMod: weld to the prop that was hit, freeze when placed on the world
		var onWorld = point.IsWorld;
		if ( !onWorld )
		{
			var joint = go.AddComponent<FixedJoint>();
			joint.Attachment = Joint.AttachmentMode.LocalFrames;
			joint.LocalFrame2 = point.GetWeldFrame( tx );
			joint.LocalFrame1 = new Transform();
			joint.AngularFrequency = 0;
			joint.LinearFrequency = 0;
			joint.Body = point.GameObject;
			joint.EnableCollision = false;
		}

		SetOwner( go );
		go.NetworkSpawn( true, null );

		if ( onWorld )
		{
			var body = go.GetComponent<Rigidbody>();
			if ( body.IsValid() ) body.MotionEnabled = false;
		}

		Track( go );
		AddUndoObject( go, "#propcannon.undo" );
		CheckContraptionStats( point.GameObject );
		FirePostToolAction( ToolInput.Primary );
	}

	bool UnderCannonLimit( Connection caller )
	{
		var max = PropCannonConfig.MaxCannons;
		if ( max < 0 || caller is null ) return true;

		var count = Scene.GetAllComponents<PropCannonEntity>()
			.Count( x => x.GetComponent<Ownable>()?.Owner == caller );

		if ( count < max ) return true;

		Log.Info( $"{caller.DisplayName} hit the prop cannon limit ({max})" );
		return false;
	}

	// ---------------------------------------------------------------- right click: copy / pick models

	/// <summary>
	/// Right click on a cannon copies its settings into the tool. GMod: right click on a cannon.
	/// </summary>
	void OnSecondary()
	{
		var cannon = _hovered;
		if ( !cannon.IsValid() )
		{
			OnPick();
			return;
		}

		var model = cannon.GetComponent<Prop>()?.Model;
		if ( model is not null ) CannonModel = ModelPath( model );
		CopyConfiguration( cannon );

		// A copy isn't a grid pick, so keep the copied custom models
		_lastCannonBody = CannonBody;
		_lastAmmoBody = AmmoBody;

		var select = TraceSelect();
		if ( select.IsValid() ) ShootEffects( select );
	}

	/// <summary>
	/// Right click on a prop takes its model as ammo, or as the cannon model with Shift.
	/// Right click on the world goes back to plain prop ammo. GMod: TOOL:RightClick.
	/// </summary>
	void OnPick()
	{
		var select = TraceSelect();
		if ( !select.IsValid() || select.IsPlayer ) return;

		if ( select.IsWorld )
		{
			AmmoPrefab = null;
			ShootEffects( select );
			return;
		}

		var root = select.GameObject.Root;
		var model = root.GetComponent<Prop>( true )?.Model ?? root.GetComponentInChildren<ModelRenderer>( true )?.Model;
		if ( model is null || model.IsError ) return;

		if ( Input.Down( "run" ) )
		{
			CannonModel = ModelPath( model );
		}
		else
		{
			AmmoModel = ModelPath( model );
			AmmoPrefab = null;
		}

		ShootEffects( select );
	}

	/// <summary>
	/// The package ident for cloud models, so other players can download them, or the local path.
	/// </summary>
	static string ModelPath( Model model ) => Cloud.ResolvePrimaryAsset( model.ResourcePath )?.FullIdent ?? model.ResourcePath;

	// ---------------------------------------------------------------- reload: remove

	void OnRemove()
	{
		var select = TraceSelect();
		if ( !select.IsValid() ) return;

		var go = select.GameObject;
		if ( !FindCannon( go ).IsValid() && !go.GetComponentInParent<PropCannonBullet>( true ).IsValid() ) return;

		Remove( go );
		ShootEffects( select );
	}

	/// <summary>
	/// Removes a cannon, or a bullet fired by a cannon. GMod: TOOL:Reload.
	/// </summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Remove( GameObject target )
	{
		if ( !target.IsValid() || !CanTarget( target ) ) return;
		if ( !FireToolAction( ToolInput.Reload ) ) return;

		var bullet = target.GetComponentInParent<PropCannonBullet>( true );
		if ( bullet.IsValid() )
		{
			if ( bullet.Cannon.IsValid() && !CanTarget( bullet.Cannon ) ) return;
			bullet.GameObject.Destroy();
			FirePostToolAction( ToolInput.Reload );
			return;
		}

		var cannon = target.GetComponentInParent<PropCannonEntity>( true );
		if ( !cannon.IsValid() ) return;

		cannon.GameObject.Destroy();
		FirePostToolAction( ToolInput.Reload );
	}

	// ---------------------------------------------------------------- previews

	Model GetPreviewModel()
	{
		var key = CannonBody + "|" + CannonModel;
		if ( _previewPath != key )
		{
			_previewPath = key;
			_previewModel = null;
			_ = LoadPreview( key, CannonBody, CannonModel );
		}

		return _previewModel;
	}

	async Task LoadPreview( string key, string body, string custom )
	{
		var model = await PropCannonConfig.ResolveBodyModelAsync( body, custom );
		if ( _previewPath == key ) _previewModel = model;
	}

	void DrawPlacementPreview( SelectionPoint select )
	{
		if ( select.IsPlayer ) return;

		var model = GetPreviewModel();
		if ( model is null ) return;

		var tx = GetPlacementTransform( select, model );
		DrawBox( model.Bounds, tx, Color.White );

		if ( AxisSize <= 0 ) return;

		// Where the bullets would go, using the tool's own direction
		var local = FireDirection.LengthSquared > 0.0001f ? FireDirection.Normal : Vector3.Up;
		var center = tx.PointToWorld( model.Bounds.Center );
		var dir = tx.Rotation * local;
		var start = center + dir * PropCannonConfig.BoundingRadius( model.Bounds ) * PropCannonConfig.RadiusMargin;
		DebugOverlay.Line( start, start + dir * AxisSize, Color.Red );
	}

	/// <summary>
	/// Shows the cannon's coordinate system. GMod: TOOL:DrawHUD.
	/// </summary>
	void DrawHoveredPreview( PropCannonEntity entity )
	{
		DrawBox( PropCannonConfig.GetModelBounds( entity.GameObject ), entity.WorldTransform, Color.Yellow );

		if ( AxisSize <= 0 ) return;

		var position = entity.MuzzlePosition;
		DebugOverlay.Line( position, position + entity.MuzzleDirection * AxisSize, Color.Red );
		DebugOverlay.Line( position, position + entity.MuzzleUp * AxisSize, Color.Blue );
		DebugOverlay.Sphere( new Sphere( position, AxisSize * 0.1f ), Color.Yellow );
	}

	/// <summary>
	/// Outlines a box with lines.
	/// </summary>
	void DrawBox( BBox box, Transform tx, Color color )
	{
		var a = box.Mins;
		var b = box.Maxs;
		var p000 = tx.PointToWorld( new Vector3( a.x, a.y, a.z ) );
		var p100 = tx.PointToWorld( new Vector3( b.x, a.y, a.z ) );
		var p010 = tx.PointToWorld( new Vector3( a.x, b.y, a.z ) );
		var p110 = tx.PointToWorld( new Vector3( b.x, b.y, a.z ) );
		var p001 = tx.PointToWorld( new Vector3( a.x, a.y, b.z ) );
		var p101 = tx.PointToWorld( new Vector3( b.x, a.y, b.z ) );
		var p011 = tx.PointToWorld( new Vector3( a.x, b.y, b.z ) );
		var p111 = tx.PointToWorld( new Vector3( b.x, b.y, b.z ) );

		DebugOverlay.Line( p000, p100, color ); DebugOverlay.Line( p100, p110, color );
		DebugOverlay.Line( p110, p010, color ); DebugOverlay.Line( p010, p000, color );
		DebugOverlay.Line( p001, p101, color ); DebugOverlay.Line( p101, p111, color );
		DebugOverlay.Line( p111, p011, color ); DebugOverlay.Line( p011, p001, color );
		DebugOverlay.Line( p000, p001, color ); DebugOverlay.Line( p100, p101, color );
		DebugOverlay.Line( p110, p111, color ); DebugOverlay.Line( p010, p011, color );
	}

}
