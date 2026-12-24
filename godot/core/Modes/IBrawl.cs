namespace Deepmaw.Core.Modes;

/// <summary>All that the modes know about fighting. Done by core/Combat/Brawl.cs.
/// The modes decide who, when and why; the brawl decides how, and owns the rival's In while Fighting is true.</summary>
public interface IBrawl : ISystem
{
    /// <summary>0..1.</summary>
    float Health(int id);
    /// <summary>On the ground, helpless.</summary>
    bool Down(int id);
    /// <summary>Beaten, but not on the ground yet: nobody swallows it before it lies there.</summary>
    bool Falling(int id);
    /// <summary>A bite or blow is being drawn back: what a watchful player can see and step out of.</summary>
    bool Winding(int id);
    /// <summary>World time of the last blow it took from another monster, and whose it was (-1 nobody).</summary>
    float HurtAt(int id);
    int HurtBy(int id);
    /// <summary>The world in which blows count (the truce is over).</summary>
    bool Open { get; set; }
    void Fight(int id, int foe);
    void Rest(int id);
    bool Fighting(int id);
    void Heal(int id, float share);
    /// <summary>Asked in every step in which one could swallow the other. True: now. False: not yet, it struggles in the jaws or has just got away.</summary>
    bool Seize(int id, int prey) => true;
    /// <summary>It has that one in its jaws to swallow it.</summary>
    bool Seizes(int id, int prey) => false;
    /// <summary>In somebody's jaws: pulling (bite, again and again) helps.</summary>
    bool Held(int id) => false;
    /// <summary>Whoever lies on the ground stays there this much longer.</summary>
    void Stay(int id, float seconds);
    /// <summary>A monster comes into the match.</summary>
    void Enter(Monster m, Skill skill, bool computer);
}
