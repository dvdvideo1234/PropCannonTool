//
// Our own model lists, the same idea as the Thruster's .tdef files but used only by the
// Prop Cannon. Each file names one model. Make new ones in the Asset Browser
// (right click > New) or by copying a file and changing the model path.
//

/// <summary>
/// A model the cannon itself can use. Shown in the tool's "Cannon body" grid.
/// </summary>
[AssetType( Name = "Prop Cannon Body", Extension = "pccannon", Category = "Sandbox" )]
public class PropCannonBodyDefinition : GameResource
{
	[Property] public Model Model { get; set; }
	[Property] public string Title { get; set; }
	[Property] public string Description { get; set; }

	/// <summary>
	/// The grid's picture: the model itself.
	/// </summary>
	public override Bitmap RenderThumbnail( ThumbnailOptions options ) => Model?.RenderThumbnail( options );
}

/// <summary>
/// A model the cannon can fire. Shown in the tool's "Ammunition body" grid.
/// </summary>
[AssetType( Name = "Prop Cannon Ammo", Extension = "pcammo", Category = "Sandbox" )]
public class PropCannonAmmoDefinition : GameResource
{
	[Property] public Model Model { get; set; }
	[Property] public string Title { get; set; }
	[Property] public string Description { get; set; }

	/// <summary>
	/// The grid's picture: the model itself.
	/// </summary>
	public override Bitmap RenderThumbnail( ThumbnailOptions options ) => Model?.RenderThumbnail( options );
}
