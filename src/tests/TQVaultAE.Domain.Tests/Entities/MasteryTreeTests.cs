using AwesomeAssertions;
using TQVaultAE.Domain.Entities;
using TQVaultAE.Domain.Helpers;
using TQVaultAE.Tests.Shared;

namespace TQVaultAE.Tests.Entities;

public class MasteryTreeTests
{
	private static readonly IReadOnlyList<MasteryTree> Trees =
	[
		TestMasteries.Tree(Masteries.Storm, """Records\Skills\Storm\IceShard.dbr"""),
		// An Atlantis skill: another folder than its mastery's
		TestMasteries.Tree(Masteries.Dream, """Records\XPack3\Skills\Dream\Atlantis01.dbr"""),
	];

	[Theory]
	[InlineData(SkillAugmentKind.Mastery, """records\skills\storm\stormmastery.dbr""", 1, Masteries.Storm)]
	[InlineData(SkillAugmentKind.Skill, """records\skills\storm\iceshard.dbr""", 2, Masteries.Storm)]
	[InlineData(SkillAugmentKind.Skill, """records\xpack3\skills\dream\atlantis01.dbr""", 2, Masteries.Dream)]
	// A pet's skill, which no pane shows
	[InlineData(SkillAugmentKind.Skill, """records\xpack\skills\dream\pet\nightmare_psionicbeam.dbr""", 2, Masteries.Dream)]
	[InlineData(SkillAugmentKind.Skill, """records\skills\itemskills\other.dbr""", 2, default(Masteries))]
	[InlineData(SkillAugmentKind.All, null, 1, default(Masteries))]
	[InlineData(SkillAugmentKind.Mastery, """records\skills\storm\stormmastery.dbr""", -1, default(Masteries))]
	public void NamedBy_GivesTheMasteriesOfTheSkillsNamed(SkillAugmentKind kind, string? target, int levels, Masteries expected)
		=> MasteryTree.NamedBy([new SkillAugment(kind, target?.ToRecordId(), levels)], Trees).Should().Be(expected);
}
