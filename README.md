# Liquid-Library
LiquidLibrary is a library mod for Probably Stolen that adds utilities that make it easier to create and register liquids, add more information to liquids, and add new efficient liquid reactions. It is created for efficiency when using many mods that add liquids and reactions at once and for compatability between dependents.

## Installation

### Regular Use
To install the mod for regular use, either visit the [steam page](https://steamcommunity.com/sharedfiles/filedetails/?id=3856450856) or download the `LiquildLibrary` folder and place it inside your `Probably Stolen\Mods` folder. If you bought the game on Steam, you can locate the `Probably Stolen` folder by right clicking on the game, selecting manage, and clicking on browse local files.

For users who just need to download this mod as a dependency for other mods, this is where you can stop.

### Dependant Mod Makers
To install the mod to be used for a dependancy that you are creating, follow the instructions above for downloading the mod from this github. After adding the file to your mods folder, to access classes in the library from your IDE, open your mod's `.csproj` file and add a new `<reference>` to your `<ItemGroup>` section. Inside the reference, Include `LiquidLibrary` and set the HintPath to the local path of the LiquidLibrary.dll file. This path will most likely be `..\..\Mods\LiquidLibrary\LiquidLibrary.dll`. Finally, so that the library is not compiled within your code, set the reference to not be private.

Your reference should look something like this:
```xml
<Reference Include="LiquidLibrary">
    <HintPath>..\..\Mods\LiquidLibrary\LiquidLibrary.dll</HintPath>
    <Private>false</Private>
</Reference>
```

Do not compile the library with your mod as it will no longer be able to see other advanced liquids and won't work as an optimization because your mod's reactions and advanced liquids will be separate from other mods. To add the library as a prerequisite for your mod, open your manifest.xml file and add the mod's id `liquid_library` to your prerequisites. If you had no previous prerequisites then it should look like this:
```xml
<Prerequisites>
    <Mod>liquid_library</Mod>
</Prerequisites>
```

If you post a mod to the steam workshop that requires this library, make sure to add the mod as a required item by clicking "Add/Remove Required Items" then select Liquid Library.

## Using The Library

This section will be split into 4 parts, each corresponding to one of the classes provided by the mod. To access any of these classes you can import the entire class by adding `using LiquidLibrary;` to your .cs file and using the class name directly. Otherwise, you can import individual classes and set custom names by adding `using [CustomName] = LiquidLibrary.[ClassName];`

### ModLiquidLibrary

ModLiquidLibrary contains a few utilities to make it easier to add and register new base liquids to the game. The main functions are covered here, but a few simpler ones are left out.

ModLiquidLibrary.GenerateLiquid:
Creates and returns a new liquid with the provided parameters. Requires the identifier, display name, and color to be passed to the function, but most other properties are optional parameters.

ModLiquidLibrary.RegisterLiquid(s):
Adds either a list of liquids or a single provided liquid to the game's liquid registry

ModLiquidLibrary.RemoveLiquid(s):
Removes either list of liquids or a single liquid from the game's registry using either strings or Liquid objects

ModLiquidLibrary.GetLiquidPartsInfo:
Returns a tuple with a dictionary containing the liquids in a provided container as well as the total liquid in the container.

ModLiquidLibrary.GetLiquidPartsInfoStr:
Same as ModLiquidLibrary.GetLiquidPartsInfo but dictionary keys are Liquid objects instead of liquid identifiers.

ModLiquidLibrary.GetLiquidPartsDict:
Same as ModLiquidLibrary.GetLiquidPartsInfo but only returns the list of liquids without the total liquid count

ModLiquidLibrary.GetLiquidPartsDictStr:
Same as ModLiquidLibrary.GetLiquidPartsInfoStr but only returns the list of liquids without the total liquid count

ModLiquidLibrary.SetContainerContents:
Sets the provided container's contents to the given list of liquid counts

ModLiquidLibrary.FormatLiquid:
Formats a liquid count into a string based on its size. Converts to uL, mL, or L with thousandth precision.

### AdvancedLiquid

AdvancedLiquid is a wrapper for base liquids that can be used to add custom parameters and tags as well as other utilities such as custom purity tables and titles, separate prices for different liquids (WIP), and a built in contaminant boolean in case contaminants need different behaviors. As of right now, vanilla liquids do not automatically have advanced liquids created for them, and there is no guarantee that every liquid will have a corresponding advanced liquid, so use them accordingly.

To create an advanced liquid, all you need is the corresponding liquid object, or you can automatically create one when creating the advanced liquid using the same parameters as ModLiquidLibrary.GenerateLiquid. Once an advanced liquid is created, it must be registered using AdvancedLiquid.RegisterAdvancedLiquid. After registering an advanced liquid, it can be removed using AdvancedLiquid.RemoveAdvancedLiquid

Custom parameters are a way to add extra information to liquids without having to deal with defaults manually. They can contain any type of information and can be reigstered by calling AdvancedLiquid.RegisterCustomParameter with a key and a default value. Mods may conflict if they use the same keys, so it is suggested that you add your mod id to the beginning of all keys, that way only mods that intend to have compatability with yours will use the key. For boolean values use tags instead. Custom parameters can be removed by calling AdvancedLiquid.RemoveCustomParameter with the key. To access a registered custom parameter call {AdvancedLiquid}.GetCustomParameter with the key and to set an advanced liquid's custom parameter, call {AdvancedLiquid}.SetCustomParameter with the key and value

Tags are effectively the same as custom parameters but for booleans instead. Tags do not have to be registered as the default value is always false. Accessing tags will be slightly more efficient than accessing a custom parameter as less checks have to be made and the underlying object is more efficient. Tags can be assigned via {AdvancedLiquid}.AddTag or {AdvancedLiquid}.RemoveTag and can be accessed via {AdvancedLiquid}.IsTag.

Advanced liquids can be retrieved via AdvancedLiquid.GetAdvancedLiquid provided an identifier or a liquid object. Alternatively, AdvancedLiquid.GetAdvancedLiquidNullable does the same but does not give an error when the advanced liquid does not exist.

Custom purities can be set by assigning to {AdvancedLiquid}.purity_array and {AdvancedLiquid}.purity_titles. If you assign custom purity values, make sure to set {AdvancedLiquid}.has_custom_purities to true to indicate to other mods that the purities set are intended. purity_array should be a list of doubles with the minimum purity of the corresponding purity title and purity_titles should be a list of strings with the names of the purities. The default values are the same as the game's water purities. To get the purity string, call {AdvancedLiquid}.GetPurityString with the purity index or the actual purity. The purity index can be retrieved using {AdvancedLiquid}.GetPurityIndex with the purity. There are currently no built in functions to calculate the purity of an advanced liquid in a container.

Custom pricing is not built into the AdvancedLiquid class yet, aside from {AdvancedLiquid}.price, which is not used in library methods. A general solution for prices is in the works and will be added soon.

AdvancedLiquid also has a few utility functions such as AdvancedLiquid.ContainsAdvancedLiquid, AdvancedLiquid.ContainsAdvancedLiquidTag(s), and AdvancedLiquid.GetAdvancedLiquid. For more information on these functions see their summary.

### GenericLiquidReaction

GenericLiquidReactions are a way to efficiently add new reactions to the game without requiring harmony patches or advanced math. Liquid reactions also include more advanced options not seen in vanilla reactions such as exothermic and endothermic reactions. Currently base reactions can only have one product liquid, but that will likely be changed soon.

To create a GenericLiquidReaction, you need a reaction identifier for debugging purposes, a dictionary of product liquid objects and the amount of product created, and a dictionary of reactant liquid objects and the amount of that reactant that is used. Created reactions are not automatically registered. See LiquidReactionHandler to register liquids. To create a reaction with no product, set the product to any liquid and set {GenericLiquidReaction}.product_multiplier to 0.

To set the maximum reactions that can occur within a frame, set {GenericLiquidReaction}.max_reaction_multiplier.

To set the reaction to be temperature sensitive, use {GenericLiquidReaction}.SetReactionTemperatureSettings.

To set the reaction to be exothermic or endothermic, set the {GenericLiquidReaction}.exothermality value. Positive values are exothermic and negative values are endothermic. Released heat is based on the number of reactions that occur, meaning that increasing the product multiplier or reactant multiplier reduces the amount of heat produced per volume of liquid reacted.

To allow the reaction to overflow set {GenericLiquidReaction}.overflows to true.

GenericLiquidReactions have a default reaction behavior that handles most generic cases, but it can be overridden. Firstly, the {GenericLiquidReaction}.OnProcessReactionEarly function returns a bool that tells the reaction handler whether or not to continue with the reaction. If this isn't enough, the {GenericLiquidReaction}.OnProcessReactionLate function allows you to make modifications to the container and its contents after the default reaction has processed. If neither of these are sufficient, {GenericLiquidReaction}.OnProcessReaction can be overridden, but it must handle {GenericLiquidReaction}.OnProcessReactionEarly and Late on its own. To see the format of the functions required for {GenericLiquidReaction}.OnProcessReaction and {GenericLiquidReaction}.OnProcessReactionLate see GenericLiquidReaction.ProcessReaction.

### LiquidReactionHandler

LiquidReactionHandler processes registered reactions after the game's default reactions are handled. There are no utilities in the class except functions to register and remove reactions. In order to clean up reactions when your mod is disabled, store them in a list where they are registered as reactions cannot be retrieved using their identifiers.

To register a reaction or a list of reactions use LiquidReactionHandler.RegisterReaction(s).

To remove a reaction or list of reactions use LiquidReactionHandler.RemoveReaction(s). Avoid removing reactions except when the mod is disabling as it can be slow when there are many registered reactions.