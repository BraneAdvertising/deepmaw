using System.Collections.Generic;

namespace Making;

/// <summary>How much of what is drawn is really there. A recipe draws the outside; a sofa is mostly foam and air, a suitcase is empty, and a lorry has a motor that nobody sees. The weight that follows from the shapes is multiplied by this number: 1 as drawn (all that are not named here), 0.07 mostly air, above 1 there is more inside than is drawn.
/// The only place for such numbers. They aim at the middle of what the real thing weighs (tools/make/sizes.tsv), and the workshop says when one is out of range. A thing that was wished of another material (a stone sofa, a golden bear) is solid: there the number does not count.</summary>
public static class Fillings
{
    public static float Of(string recipe) => all.TryGetValue(recipe, out float k) ? k : 1;
    public static IEnumerable<string> Named => all.Keys;
    static readonly Dictionary<string, float> all = new()
    {
        // foam, springs and air
        ["sofa"] = 0.07f, ["armchair"] = 0.08f, ["bed"] = 0.115f, ["double bed"] = 0.09f, ["office chair"] = 0.3f, ["bar stool"] = 0.4f, ["teddy bear"] = 0.09f, ["scarecrow"] = 0.105f,
        // empty, or thinner than it is drawn
        ["suitcase"] = 0.066f, ["tent"] = 0.042f, ["hat"] = 0.09f, ["top hat"] = 0.115f, ["umbrella"] = 0.2f, ["lantern"] = 0.28f, ["bookcase"] = 0.38f, ["desk"] = 0.48f, ["dog house"] = 0.18f, ["mirror"] = 0.26f, ["clock"] = 0.2f, ["grandfather clock"] = 0.23f, ["compass"] = 0.22f, ["disco ball"] = 0.2f, ["crown"] = 0.3f, ["smartphone"] = 0.52f, ["sandwich board"] = 0.26f, ["wheelbarrow"] = 0.3f, ["lawn mower"] = 0.54f, ["christmas tree"] = 0.11f,
        // drawn twice: the bricks and the core they stand in
        ["brick wall"] = 0.47f,
        // bodies drawn stouter than they are (the animals that can walk weigh what they should without a number)
        ["panda"] = 0.7f, ["hippo"] = 0.36f, ["rhino"] = 0.5f, ["squirrel"] = 0.2f, ["bee"] = 0.15f, ["ladybird"] = 0.15f, ["butterfly"] = 0.11f,
        // more inside than is drawn: motors, seats, floors, ballast, flesh under the feathers
        ["ambulance"] = 1.7f, ["bus"] = 1.9f, ["school bus"] = 2, ["taxi"] = 1.33f, ["steam engine"] = 5.2f, ["washing machine"] = 2, ["sailing ship"] = 8.9f, ["skyscraper"] = 6, ["ostrich"] = 3.2f,
    };
}
