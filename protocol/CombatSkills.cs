namespace Lostshard.Protocol;

public enum CombatSkill : byte { Swordsmanship, Magery, Brawling, Archery }

public readonly record struct CombatSkills(byte Swordsmanship, byte Magery, byte Brawling = 0, byte Archery = 0)
{
    public const int PerSkillCap = 20;
    public const int TotalCap = 24;

    public int Total => Swordsmanship + Magery + Brawling + Archery;

    public CombatSkills Train(CombatSkill skill)
    {
        if (Total >= TotalCap)
            return this;
        return skill switch
        {
            CombatSkill.Magery => this with { Magery = (byte)Math.Min(PerSkillCap, Magery + 1) },
            CombatSkill.Brawling => this with { Brawling = (byte)Math.Min(PerSkillCap, Brawling + 1) },
            CombatSkill.Archery => this with { Archery = (byte)Math.Min(PerSkillCap, Archery + 1) },
            _ => this with { Swordsmanship = (byte)Math.Min(PerSkillCap, Swordsmanship + 1) }
        };
    }

    public CombatSkills Lower(CombatSkill skill) => skill switch
    {
        CombatSkill.Magery => this with { Magery = (byte)Math.Max(0, Magery - 1) },
        CombatSkill.Brawling => this with { Brawling = (byte)Math.Max(0, Brawling - 1) },
        CombatSkill.Archery => this with { Archery = (byte)Math.Max(0, Archery - 1) },
        _ => this with { Swordsmanship = (byte)Math.Max(0, Swordsmanship - 1) }
    };

    public CombatSkills Normalize()
    {
        var sword = Math.Min(PerSkillCap, (int)Swordsmanship);
        var magic = Math.Min(Math.Min(PerSkillCap, TotalCap - sword), Magery);
        var unarmed = Math.Min(Math.Min(PerSkillCap, TotalCap - sword - magic), Brawling);
        return new((byte)sword, (byte)magic, (byte)unarmed,
            (byte)Math.Min(Math.Min(PerSkillCap, TotalCap - sword - magic - unarmed), Archery));
    }
}
