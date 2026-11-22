
This is the Cities Skylines 2 version of Write Everywhere ([CS1 mod version here](https://steamcommunity.com/sharedfiles/filedetails/?id=2887458944)). 
It keep some of the features from the CS1 version plus some new features that are only possible in CS2.

For detailed reference and samples, [look this repository](https://github.com/klyte45/CS2-WriteEverywhereFiles).

## Suggested usages

- Add texts in game from properties of any object of the game
- Add textured planes to simulate structures, like walls and signs
- Make color-animated planes with images (requires some coding)
- Add plates to the vehicles of the game with the style you wish.

This list isn't exhaustive and many more uses are already possible. Use your imagination!

## Requirements

This mod is simpler to understand when compared with its CS1 version, but it still being a mod with a lot of stuff that must be discovered by the users - specially at this moment.

More documentation will be added in the future.

## Write Everywhere modules

**IMPORTANT NOTE:** Be awared that WE modules may be publish by anyone, and I'm not responsible by the content of these modules. Use them at your own risk. **Always verify the sources of any modules you decide to use.**

They are designed to add automatically new content into the Write Everywhere, like:

- Image atlases
- Default layouts to assets
- Importable layouts (into City Layouts tab)
- Fonts to be imported

Notice that fonts will always require manual install in the city (by adding them in the City Fonts tab). To make things easier, was added a button to list all mods that registered fonts/layouts in Write Everywhere 
at file picker dialog.

If you are interested to create your own modules, take a look at [this template repository](https://github.com/klyte45/CS2-WEModuleTemplate).

This feature was heavily inspired by the [Station Entrance Visuals](https://mods.paradoxplaza.com/mods/94028/Windows) by rodrigmatrix.

## Features detailing


### Custom meshes

The custom meshes added to WE shall be at `objMeshes` folder, and they must be in `obj` format. They shall have the following properties:
  - Must have **vertices, normals, uv and triangles**. They must contain just one mesh.
  - The meshes can be used only for Image type nodes, and they will be listed by name in the WE UI.
  - The exported xml with custom meshes will have a new attribute `mesh` on the `imageMesh` node. It will point the mesh name (and like atlases names, names containing `:` will point to mods meshes when it becomes supported).
  - Formulas for switching meshes are not available *at this moment*.
  - Modules can't export nor register meshes into WE *at this moment*.
  - You can't import a mesh to current city savegame *at this moment*.
  - There are no limitations on sizes for meshes - **use it at your own risk**.
	
It's pretty easy make a compatible file from blender, just export it as Wavefront OBJ and make sure to check the options for exporting normals, UVs and triangles.
The mesh will be loaded into the game as it is, so you can use any size you want, but remember that bigger meshes will require more resources from the game and may cause performance issues.

For now, there are no LOD support for custom meshes.

Like images, you can reload the meshes from the Options menu while in game.

### Image atlases

Image atlases are a group of images stored together in a folder, and since 0.4 can have a custom shape:
- These images shall not be bigger than **2046x2046** pixels in size
- All images shall be in PNG format
- The images can have other special images like the asset textures of the game have.
  - The naming convention follow the same shown [at CS2 official Wiki page about asset creation](https://cs2.paradoxwikis.com/Asset_Creation_Guide) - except that the `_BaseColor` isn't used because it is the default image name.
  - EX: a normal image for the file `ABC.png` (a base color image) shall be named `ABC_Normal.png` to be loaded as normal map of the first image.
  - The same details of each image applies to WE planes.
- It's not required to all images to follow the texture good practices about sizing (always power of 2 size, not less than 512px each side, etc). All images in an Image Atlas are joined into an image that follow that rules.
- After selecting a valid atlas and image, you can choose the mesh the atlas will unwrap. 
  - The mesh shall be a custom mesh (added at `objMeshes` folder). They will be listed by name in the WE UI. (FUTURE FEATURE: WE Modules will be able to register meshes too)
  - The mesh UVs will be updated to fit the atlases coordinate for that image.

### Fonts

- All fonts shall be in TTF format. Use converters online to use other format, converting that font as TTF.
- Some TTF files format are not supported due game limitations. When face this problem, try converting it to OTF then getting back to TTF and try again with this last one.

### Shaders

The shaders currently supported by WE are: **Default**, **Glass** and **Decal**
- The Default shader is the most used shader in the game, and shall be the right choice most of time
- The Glass shader is semitransparent, can be useful in many situations too
- The Decal shader only works for images and texts. It projects into meshes that have the same decal flags in their material. The flags are editable at UI and they can be added also over WE surfaces using the shaders above.

### Variables

Variables are string key-value pairs setup at a WE component. Useful for recycling layouts that change very few stuff based on a parameter. They are inherited to all WE components at its descendant tree and can be overridden by their children at any time.
- To read variables in a custom C# method, add a `Dictionary<string,string>` as second parameter of the method, the first shall be from the type which the method will get used in the formulae pipeline.
- Both key and value are limited to 30 characters length.
- At moment, there's no use without custom functions (vanilla WE). The `WEParameterFn` class contains just debug methods for now.

### Pseudo-Static Layouts / Update Groups

Use **Update Groups** to freeze formulae after evaluation and refresh them only when the underlying data changes (lower refresh cost for mostly-static layouts). Builtin formulae may suggest an adequate update group for your expression. Modules can reserve a namespace group prefix and drive refreshes through the soft-dependency bridge.

Full instructions (claiming a namespace, registering groups, Refresh / bridge setup): [Pseudo-Static Layouts reference](https://github.com/klyte45/CS2-WriteEverywhere/_ReferenceDocs/PseudoStaticLayouts/README.md).

## Sublayout instancing arrays

Since 0.3, it's possible to setup layouts instances to be generated as a layout array, expanding in all three axis.

- Limited to 256 instances, 100 items per axis row (only will render the first 256 of them)
- Quantity of instances may be controlled manually or using formulae; values < 0 will fill the entire array size while any other number will be read literally (up to 256)
- Can control format and axis order for growth
- Can setup incomplete rows alignment (left, center, right or justified) based on full width of a completed row in any axis
- Pivot alignment based on recent Pivot feature for axis X and Y, special axis Z pivot field on the new Instancing window
- Use the variable `$idx` to retrieve the current index of the generated layout, at sublayouts formulaes 

## FAQ

First of all, read the [files repository](https://github.com/klyte45/CS2-WriteEverywhereFiles) to get the basic information.

- **How can I find the properties of the objects to get the texts?**
  - If what you want is not in the builtin functions, so you will need to use modders tools like [Scene Explorer](https://mods.paradoxplaza.com/mods/74285/Windows) to inspect the objects you want to extract information from.
- **There's any Discord server I can ask for help with this mod?**
  - No, I have no specific Discord server for support. Leave your questions at Paradox forums and I will response as soon as I can.
  - You can ask for assistance in general Discord servers from CS2, may I be there but I can't promise I will be able to respond.
- **There are any videos showing how to use this mod?**
  - Not from me. Maybe fellow youtubers/streamers can learn stuff from this mod and make videos in the future (let me know if you do any to highlight here)

## Special thanks
I want to thank the people that helped me with CS2 modding since first days, specially mentioning **yenyang** and **krzychu**. Also thanks **Chameleon**, **Mimonsi** and **Nullpinter** for testing the mod during the development process.


