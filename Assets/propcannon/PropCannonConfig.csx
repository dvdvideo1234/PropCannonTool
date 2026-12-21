//
// Prop Cannon for s&box Sandbox.
// Original Garry's Mod addon by Lexi, ported to GM13 by dvd_video (PropCannonTool).
//
// Limits and helpers. The GMod "propcannon_max*" convars are constants here: a script
// with [ConVar] (or [Alias]) stops every script in the game from loading.
//

/// <summary>
/// Limits and shared helpers for the prop cannon.
/// </summary>
public sealed class PropCannonConfig
{
	/// <summary>Maximum prop cannons per player. -1 = unlimited.</summary>
	public const int MaxCannons = 10;
	public const float MaxRecoil = 1f;
	public const float MaxFireDelay = 50f;
	public const float MaxKillDelay = 30f;
	public const float MaxExplosivePower = 200f;
	public const float MaxExplosiveRadius = 500f;
	public const float MaxFireMass = 50000f;
	public const float MaxFireForce = 500000f;

	/// <summary>Multiplier for turning bullets to follow their velocity. 0 disables it.</summary>
	public const float AlignVelocity = 0f;

	/// <summary>Cannon body used when the chosen one can't be read.</summary>
	public const string DefaultBody = "propcannon/cannons/oildrum.pccannon";

	/// <summary>Ammunition used when the chosen one can't be read.</summary>
	public const string DefaultAmmo = "propcannon/ammo/watermelon.pcammo";

	/// <summary>Fraction of the bounding radius used to place the bullet outside the cannon.</summary>
	public const float RadiusMargin = 0.6f;

	/// <summary>
	/// Loads a model from a local path or a cloud package ident (org.name). Null when it can't.
	/// </summary>
	public static async Task<Model> LoadModelAsync( string path )
	{
		if ( string.IsNullOrWhiteSpace( path ) ) return null;

		if ( path.Contains( '/' ) || path.EndsWith( ".vmdl", StringComparison.OrdinalIgnoreCase ) )
		{
			var model = Model.Load( path );
			if ( model is null || model.IsError ) return null;
			return model;
		}

		var cloud = await Cloud.Load<Model>( path );
		if ( cloud is null || cloud.IsError ) return null;
		return cloud;
	}

	/// <summary>
	/// Reads the model out of one of our .pccannon / .pcammo files.
	/// </summary>
	/// <remarks>
	/// Scripts can declare these resource types (so the editor and the grids know them), but the
	/// game loads resource files before scripts compile, so GameResource.Load returns nothing.
	/// So the file is read as text instead. In the editor the source file (JSON) is there. A
	/// published addon only ships the compiled file (path + "_c"), which still holds the same JSON
	/// as plain UTF-8 text, so the "Model" value is found by a text search that works on both.
	/// </remarks>
	public static Model LoadDefinitionModel( string path )
	{
		if ( string.IsNullOrWhiteSpace( path ) ) return null;

		var modelPath = FindModelPath( ReadDefinitionText( path ) );
		if ( string.IsNullOrWhiteSpace( modelPath ) ) return null;

		var model = Model.Load( modelPath );
		if ( model is null || model.IsError ) return null;
		return model;
	}

	/// <summary>
	/// The text of the source file when it exists (editor), otherwise of the compiled one (published).
	/// </summary>
	static string ReadDefinitionText( string path )
	{
		if ( FileSystem.Mounted.FileExists( path ) )
			return FileSystem.Mounted.ReadAllText( path );

		var compiled = path + "_c";
		if ( FileSystem.Mounted.FileExists( compiled ) )
			return FileSystem.Mounted.ReadAllText( compiled );

		return null;
	}

	/// <summary>
	/// Finds the value of "Model": "..." by plain text search, so it also works inside a compiled file.
	/// </summary>
	static string FindModelPath( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return null;

		var key = text.IndexOf( "\"Model\"" );
		if ( key < 0 ) return null;

		var colon = text.IndexOf( ':', key );
		if ( colon < 0 ) return null;

		var start = text.IndexOf( '"', colon + 1 );
		if ( start < 0 ) return null;

		var end = text.IndexOf( '"', start + 1 );
		if ( end < 0 ) return null;

		return text.Substring( start + 1, end - start - 1 );
	}

	/// <summary>
	/// The model of a cannon body file (.pccannon).
	/// </summary>
	public static Model LoadBodyModel( string path )
	{
		var model = LoadDefinitionModel( path );
		if ( model is null ) model = LoadDefinitionModel( DefaultBody );
		return model;
	}

	/// <summary>
	/// The model of an ammunition file (.pcammo).
	/// </summary>
	public static Model LoadAmmoModel( string path )
	{
		var model = LoadDefinitionModel( path );
		if ( model is null ) model = LoadDefinitionModel( DefaultAmmo );
		return model;
	}

	/// <summary>
	/// The path when it names one of our files with the right extension, otherwise the default.
	/// Fixes settings saved by older versions (Thruster .tdef paths).
	/// </summary>
	public static string ValidDefinition( string path, string extension, string fallback )
	{
		if ( string.IsNullOrWhiteSpace( path ) ) return fallback;
		if ( !path.EndsWith( extension, StringComparison.OrdinalIgnoreCase ) ) return fallback;
		return path;
	}

	/// <summary>
	/// The custom cannon model when one is set, otherwise the chosen cannon body.
	/// </summary>
	public static async Task<Model> ResolveBodyModelAsync( string body, string custom )
	{
		if ( !string.IsNullOrWhiteSpace( custom ) )
		{
			var customModel = await LoadModelAsync( custom );
			if ( customModel is not null ) return customModel;
		}

		return LoadBodyModel( body );
	}

	/// <summary>
	/// The custom ammunition model when one is set, otherwise the chosen ammunition.
	/// </summary>
	public static async Task<Model> ResolveAmmoModelAsync( string body, string custom )
	{
		if ( !string.IsNullOrWhiteSpace( custom ) )
		{
			var customModel = await LoadModelAsync( custom );
			if ( customModel is not null ) return customModel;
		}

		return LoadAmmoModel( body );
	}

	/// <summary>
	/// The local bounds of whatever model the object renders.
	/// </summary>
	public static BBox GetModelBounds( GameObject go )
	{
		var prop = go.GetComponent<Prop>( true );
		if ( prop.IsValid() && prop.Model is not null ) return prop.Model.Bounds;

		var renderer = go.GetComponentInChildren<ModelRenderer>( true );
		if ( renderer.IsValid() && renderer.Model is not null ) return renderer.Model.Bounds;

		return BBox.FromPositionAndSize( Vector3.Zero, 8f );
	}

	/// <summary>
	/// Half the diagonal of the bounds, like GMod's BoundingRadius.
	/// </summary>
	public static float BoundingRadius( BBox bounds ) => bounds.Size.Length * 0.5f;

	/// <summary>
	/// A size that is at least one unit on every axis, for box colliders.
	/// </summary>
	public static Vector3 SafeSize( Vector3 size ) => new Vector3( MathF.Max( size.x, 1f ), MathF.Max( size.y, 1f ), MathF.Max( size.z, 1f ) );

	/// <summary>
	/// A rotation that turns the local <paramref name="from"/> axis onto <paramref name="to"/>.
	/// </summary>
	public static Rotation AlignAxis( Vector3 from, Vector3 to )
	{
		var fromUp = MathF.Abs( from.z ) > 0.99f ? Vector3.Forward : Vector3.Up;
		var toUp = MathF.Abs( to.z ) > 0.99f ? Vector3.Forward : Vector3.Up;
		return Rotation.LookAt( to, toUp ) * Rotation.LookAt( from, fromUp ).Inverse;
	}

	/// <summary>
	/// The player object that belongs to a connection, so explosions credit the right person.
	/// </summary>
	public static GameObject FindPlayerObject( Scene scene, Connection owner )
	{
		if ( owner is null || !scene.IsValid() ) return null;

		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( player.Network.Owner == owner ) return player.GameObject;
		}

		return null;
	}
}

/// <summary>
/// Optional settings for custom ammunition. Put this on a scripted entity's prefab to change how
/// the cannon fires it. Replaces the GMod BULLET.Cannon* keys.
/// </summary>
[Title( "Prop Cannon Ammo Settings" ), Icon( "settings" )]
public sealed class PropCannonAmmoSettings : Component
{
	/// <summary>
	/// The bullet's local axis that points along the fire direction. GMod: BULLET.CannonAimAxis.
	/// </summary>
	[Property] public Vector3 AimAxis { get; set; } = Vector3.Up;

	/// <summary>
	/// Whether the bullet is turned to follow its velocity. GMod: BULLET.CannonEnAlign.
	/// </summary>
	[Property] public bool EnableAlign { get; set; } = true;

	/// <summary>
	/// Overrides the alignment strength when above zero. GMod: BULLET.CannonVeAlign.
	/// </summary>
	[Property] public float AlignOverride { get; set; } = 0f;
}
