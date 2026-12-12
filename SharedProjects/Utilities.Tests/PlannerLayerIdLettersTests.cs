using System;
using System.Collections.Generic;
using System.Linq;
using Utilities.Planner;
using Xunit;

namespace Utilities.Tests
{
    /// <summary>
    /// Letters in layer IDs: each number of an ID may wear one small letter ("51a_01c_12d"). A capital reads as the small
    /// letter; a lettered number comes after its plain one and before the next; the words of one fixed list (2D, 3D, 4D)
    /// are never a number of an ID. Every ID without a letter reads exactly as before (the other test classes). The naming
    /// cases mirror the Planner's layerIdLetters.test.ts, case for case where the exporter has the reader; the rest are
    /// the exporter's own: the layer list, Add layer, Clean up scene graph, the old names' check and fix.
    /// </summary>
    public class PlannerLayerIdLettersTests
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 11);
        private static readonly PlannerLayerIdKey Full = new PlannerLayerIdKey(51, "a", 1, "c", 12, "d");

        private static PlannerLayerIdKey Plain(int phase, int stage, int? sub = null)
        {
            return new PlannerLayerIdKey(phase, stage, sub);
        }

        private static PlannerLayerIdKey Id(string id)
        {
            return PlannerNaming.ParseLayerNameV2(id + "_X").Id;
        }

        // "<ID> | <name>" as the new names read a layer's name, or null when it is no layer.
        private static string Read(string name)
        {
            var p = PlannerNaming.ParseLayerNameV2(name);
            return p != null ? PlannerNaming.LayerIdText(p.Id) + " | " + p.Name : null;
        }

        // -------------------------------------------------------------------------------------------------------------
        // Reading a layer name

        [Fact]
        public void ALetterIsReadAfterAnyOfTheThreeNumbersAndTheIdIsWrittenWithSmallLetters()
        {
            var p = PlannerNaming.ParseLayerNameV2("51a_01c_12d_Deck");
            Assert.Equal(Full, p.Id);
            Assert.Equal("Deck", p.Name);
            Assert.Equal("51a_01c_12d_Deck", p.Label);
            Assert.Equal("51a_01 | Deck", Read("51a_01_Deck"));
            Assert.Equal("51_01c | Deck", Read("51_01c_Deck"));
            Assert.Equal("51_01_12d | Deck", Read("51_01_12d_Deck"));
            Assert.Equal("51_01_100a | Deck", Read("51_01_100a_Deck"));
            Assert.Equal("06b_05_2 | Gates", Read("6b_5_2_Gates")); // padded as the current way writes it
            Assert.Equal("51a_01c | ", Read("51a_01c"));
        }

        [Fact]
        public void ACapitalLetterReadsAsTheSmallOneAndIsNeverWritten()
        {
            var p = PlannerNaming.ParseLayerNameV2("51A_01C_12D_Deck");
            Assert.Equal(Full, p.Id);
            Assert.Equal("51a_01c_12d_Deck", p.Label);
            Assert.Equal(PlannerNaming.LayerIdKey(PlannerNaming.ParseLayerNameV2("51a_01_Deck").Id), PlannerNaming.LayerIdKey(PlannerNaming.ParseLayerNameV2("51A_01_Deck").Id));
            Assert.Equal(new PlannerLayerIdKey(51, "A", 1, "C", 12, "D"), Full);
            Assert.Equal("51a_01c_12d", new PlannerLayerIdKey(51, "A", 1, "C", 12, "D").ToString());
        }

        [Fact]
        public void AnIdWithNoLetterIsTheSameValueAsBefore()
        {
            var id = PlannerNaming.ParseLayerNameV2("51_01_12_Deck").Id;
            Assert.Equal(Plain(51, 1, 12), id);
            Assert.False(id.HasLetter);
            Assert.Equal(string.Empty, id.PhaseLetter + id.StageLetter + id.SubLetter);
            Assert.Equal(Plain(6, 5), PlannerNaming.FolderLayerId("06_05_Gates"));
            Assert.Equal(Plain(6, 5).GetHashCode(), PlannerNaming.FolderLayerId("06_05_Gates").GetHashCode());
            Assert.Equal("6_5", PlannerNaming.LayerIdKey(Plain(6, 5)));
            Assert.Equal("06_05_2", PlannerNaming.LayerIdText(Plain(6, 5, 2)));
        }

        [Fact]
        public void OneLetterANumberStraightAfterItsDigits()
        {
            // Anything else is part of the name, or no layer.
            Assert.Equal("51_01 | 12de_Deck", Read("51_01_12de_Deck")); // two letters: no sub-stage
            Assert.Equal("51_01 | 3Days_Closure", Read("51_01_3Days_Closure"));
            Assert.Equal("51_01 | a_Deck", Read("51_01_a_Deck")); // a letter alone is no number
            Assert.Null(Read("51ab_01_Deck"));
            Assert.Null(Read("a51_01_Deck"));
        }

        [Fact]
        public void TheOldReaderReadsTheSameIdAndTheNameAfterIt()
        {
            Assert.Equal(Full, PlannerNaming.FolderLayerId("51a_01c_12d_Deck"));
            Assert.Equal(Full, PlannerNaming.FolderLayerId("51A_01C_12D_Deck"));
            var p = PlannerNaming.ParseLayerName("51a_01c_12d_Deck_TBC");
            Assert.Equal(51, p.Phase);
            Assert.Equal("a", p.PhaseLetter);
            Assert.Equal(1, p.Stage);
            Assert.Equal("c", p.StageLetter);
            Assert.Equal(12, p.SubStage);
            Assert.Equal("d", p.SubLetter);
            Assert.True(p.HasLetter);
            Assert.Equal("Deck", p.Name);
            Assert.Equal("51a_01c_12d_Deck", p.Label);
            Assert.True(p.Tbc);
            Assert.False(p.Legacy);
            Assert.Equal(Full, p.ToId());
            Assert.Equal(new PlannerLayerIdKey(51, "a", 1, null, null, null), PlannerNaming.FolderLayerId("51a_01 Deck"));
            // Its dates are read as any layer's.
            var dated = PlannerNaming.ParseLayerName("51a_01_Deck_17-08-26_18-09-26");
            Assert.Equal("Deck", dated.Name);
            Assert.Equal("2026-08-17", PlannerNaming.ToIsoDate(dated.Start));
            Assert.Equal("2026-09-18", PlannerNaming.ToIsoDate(dated.End));
            // The older, looser spellings know no letters: the number before the letter is not taken either.
            Assert.Equal(Plain(51, 1), PlannerNaming.FolderLayerId("51 01 3a Deck"));
            Assert.Equal(Plain(51, 1), PlannerNaming.FolderLayerId("51__01_3a_Deck"));
            Assert.Null(PlannerNaming.ParseLayerName("5a_Retainment"));
            Assert.Null(PlannerNaming.ParseLayerName("06a-2_Hoarding"));
            Assert.False(PlannerNaming.ParseLayerName("51_01_12_Deck").HasLetter);
            // The old Ph/St tags know none either.
            Assert.Null(PlannerNaming.ParseMeshName("Ph51a_St01_IN_Kerb"));
            Assert.Null(PlannerNaming.ParseMeshName("Ph51_St01a_IN_Kerb"));
        }

        // -------------------------------------------------------------------------------------------------------------
        // The ignore list

        [Fact]
        public void TheIgnoreListIs2D3DAnd4D()
        {
            Assert.Equal(new[] { "2D", "3D", "4D" }, PlannerNaming.IgnoredIdWords.ToArray());
            Assert.True(PlannerNaming.IsIgnoredIdWord("3d"));
            Assert.False(PlannerNaming.IsIgnoredIdWord("03d"));
            Assert.False(PlannerNaming.IsIgnoredIdWord("5d"));
        }

        [Fact]
        public void AListedWordIsNeverANumberOfAnIdInAnyCapitals()
        {
            // It starts the name.
            Assert.Equal("51_01 | 3D_Survey", Read("51_01_3D_Survey"));
            Assert.Equal("51_01 | 3d_Survey", Read("51_01_3d_Survey"));
            Assert.Equal("51_01 | 2D_Plans", Read("51_01_2D_Plans"));
            Assert.Equal("51_01 | 4D_Model", Read("51_01_4D_Model"));
            Assert.Equal(Plain(51, 1), PlannerNaming.FolderLayerId("51_01_3D_Survey"));
            Assert.Equal("3D_Survey", PlannerNaming.ParseLayerName("51_01_3D_Survey").Name);
            Assert.Null(Read("3D_01_Survey")); // nor a phase
            Assert.Null(Read("51_3D_Survey")); // nor a stage: one number is no layer on the new names
        }

        [Fact]
        public void OnlyTheWordItself()
        {
            // A number written with a zero, or another letter, is an ID.
            Assert.Equal("03d_01 | Deck", Read("03d_01_Deck"));
            Assert.Equal("51_03d | Deck", Read("51_03d_Deck"));
            Assert.Equal("51_01_3e | Deck", Read("51_01_3e_Deck"));
            Assert.Equal("51_01_13d | Deck", Read("51_01_13d_Deck"));
        }

        // -------------------------------------------------------------------------------------------------------------
        // Order, keys and text

        private static List<string> Sorted(params string[] ids)
        {
            // A stable sort, as JavaScript's is.
            return ids.Select(Id).OrderBy(x => x, Comparer<PlannerLayerIdKey>.Create(PlannerNaming.CompareLayerIds)).Select(PlannerNaming.LayerIdText).ToList();
        }

        [Fact]
        public void IdsAreOrderedByNumberThenLetterAtEveryPlace()
        {
            Assert.Equal(new[] { "51_01", "51_02", "51a_01", "51b_01", "52_01" }, Sorted("52_01", "51b_01", "51_02", "51a_01", "51_01"));
            Assert.Equal(
                new[] { "51_01", "51_01_1", "51_01_1a", "51_01_1z", "51_01_2", "51_01_10", "51_01a", "51_01a_1", "51_02" },
                Sorted("51_02", "51_01a", "51_01_2", "51_01_1a", "51_01_1", "51_01", "51_01_10", "51_01a_1", "51_01_1z"));
            Assert.True(PlannerNaming.PhaseStageRank(Id("51z_99z_999z")) < PlannerNaming.PhaseStageRank(Plain(52, 0)));
            // A missing sub-stage still sorts before sub-stage 0.
            Assert.Equal(new[] { "51_01a", "51_01a_0", "51_01a_0a" }, Sorted("51_01a_0a", "51_01a_0", "51_01a"));
            // Without a letter, the order is as it was.
            Assert.Equal(new[] { "02_02", "02_02_1", "02_02_3", "02_02_10", "02_02_100", "02_03" }, Sorted("02_03", "02_02_100", "02_02_10", "02_02_3", "02_02", "02_02_1"));
        }

        [Fact]
        public void ALetterMakesAnotherLayer()
        {
            var a = Id("51a_01");
            var b = Id("51_01");
            var c = Id("51_01a");
            Assert.Equal(3, new[] { a, b, c }.Select(PlannerNaming.LayerIdKey).Distinct().Count());
            Assert.Equal(3, new HashSet<PlannerLayerIdKey>(new[] { a, b, c, Id("51A_01"), Id("51_01A") }).Count);
            Assert.NotEqual(a, b);
            Assert.Equal("51a_1c_12d", PlannerNaming.LayerIdKey(Full));
            Assert.True(PlannerNaming.SameStage(a, b)); // stage 01 in two phases
            Assert.False(PlannerNaming.SameStage(b, c));
            Assert.False(PlannerNaming.SameStage(Id("51_01_2"), Id("51_01_2a")));
            Assert.True(PlannerNaming.SameStage(Id("51_01c"), Id("51_01c_2a"))); // a whole stage covers its sub-stages
            Assert.False(PlannerNaming.SamePhase(a, b));
            Assert.True(PlannerNaming.SamePhase(a, Id("51a_07")));
            // The name trap is told by the whole stage, letters and all.
            Assert.True(PlannerNaming.IsNameTrap(Id("51a_01c"), Id("51a_01c_24")));
            Assert.True(PlannerNaming.IsNameTrap(Id("51_01"), Id("51_01_2a")));
            Assert.False(PlannerNaming.IsNameTrap(Id("51_01"), Id("51a_01_2")));
            Assert.False(PlannerNaming.IsNameTrap(Id("51_01"), Id("51_01c_2")));
        }

        [Fact]
        public void EachNumberIsWrittenWithItsLetter()
        {
            Assert.Equal("51a_01c_12d", PlannerNaming.LayerIdText(Full));
            Assert.Equal("51a_01c_12d", Full.ToString());
            Assert.Equal("51a", PlannerNaming.PhaseText(Full));
            Assert.Equal("6", PlannerNaming.PhaseText(Plain(6, 5)));
            Assert.Equal("51a_01c", PlannerNaming.LayerIdText(PlannerNaming.WholeStage(Full)));
            Assert.Equal(Plain(6, 5), PlannerNaming.WholeStage(Plain(6, 5, 2)));
        }

        // -------------------------------------------------------------------------------------------------------------
        // Activity and object names

        [Fact]
        public void AnActivityIsNamedForALetteredLayerAndItsEventLayerReadBack()
        {
            var phaseOnly = new PlannerLayerIdKey(51, "a", 1, null, null, null);
            Assert.Equal("Kerb_IN_51a_01c_12d", PlannerNaming.ActivityNameV2("Kerb", PlannerTaskType.Install, Full));
            Assert.Equal(Full, PlannerNaming.ActivityEventLayer("Kerb_IN_51a_01c_12d", null));
            Assert.Equal(phaseOnly, PlannerNaming.ActivityEventLayer("Kerb_RM_51A_01", null));
            Assert.Equal(Full, PlannerNaming.ActivityEventLayer("Kerb_IN_51a_01c_12d night works", "51_01_Deck"));
            Assert.Equal(phaseOnly, PlannerNaming.ActivityEventLayer("Kerb works", "51a_01_Deck"));
        }

        [Fact]
        public void AnObjectsTrailingTagNamesALetteredLayerAndAListedWordAfterATagNamesNone()
        {
            var sub = PlannerNaming.ParseObjectNameV2("IN_Gate_RM_06_05_2b");
            Assert.Equal(PlannerTaskType.Install, sub.Lead);
            Assert.Equal(PlannerTaskType.Dismantle, sub.Trail);
            Assert.Equal("Gate", sub.Own);
            Assert.Equal(new PlannerLayerIdKey(6, null, 5, null, 2, "b"), sub.Ref);
            var phase = PlannerNaming.ParseObjectNameV2("IN_Gate_RM_06B_05");
            Assert.Equal(PlannerTaskType.Dismantle, phase.Trail);
            Assert.Equal(new PlannerLayerIdKey(6, "b", 5, null, null, null), phase.Ref);
            Assert.Null(PlannerNaming.ParseObjectNameV2("IN_Scan_RM_06_05_3D").Ref);
            // Its own layer, with its letter, reads as the plain trailing tag.
            var own = PlannerNaming.ParseObjectNameV2("IN_Gate_RM_06b_05", new PlannerLayerIdKey(6, "b", 5, null, null, null));
            Assert.Equal(PlannerTaskType.Dismantle, own.Trail);
            Assert.Null(own.Ref);
            Assert.Equal(new[] { PlannerNamingCode.OwnLayer }, own.Issues.ToArray());
            // The plain twin is another layer: a reference to it stays one.
            Assert.Equal(Plain(6, 5), PlannerNaming.ParseObjectNameV2("IN_Gate_RM_06_05", new PlannerLayerIdKey(6, "b", 5, null, null, null)).Ref);
            // A reference to a lettered layer the model does not have is one to a layer nobody has.
            var issues = PlannerNaming.NamingIssuesV2(
                new[] { new PlannerObjectLayer { Name = "IN_Gate_RM_06b_05", Layer = Plain(6, 4) }, new PlannerObjectLayer { Name = "IN_Post_RM_06_05", Layer = Plain(6, 4) } },
                new[] { Plain(6, 4), Plain(6, 5) });
            var unknown = Assert.Single(issues, i => i.Code == PlannerNamingCode.UnknownLayer);
            Assert.Equal(new[] { "IN_Gate_RM_06b_05" }, unknown.Names.ToArray());
        }

        // -------------------------------------------------------------------------------------------------------------
        // Phase groups

        private static string GroupPhase(string name)
        {
            int phase;
            string letter;
            return PhasingNameFixer.TryReadPhaseGroup(name, out phase, out letter) ? phase + "|" + letter : null;
        }

        [Fact]
        public void ALetteredPhaseHasAGroupOfItsOwn()
        {
            Assert.Equal("51|a", GroupPhase("_51a_Bridge_Works"));
            Assert.Equal("51|a", GroupPhase("_51A_Bridge_Works"));
            Assert.Equal("51|", GroupPhase("_51_Bridge_Works"));
            Assert.Equal("_51a_Bridge_Works", PlannerSchedule.ParsePhaseGroup("_51a_Bridge_Works"));
            Assert.Equal("51a", PhasingNameFixer.PhaseGroupKey("_51A_Bridge_Works"));
            Assert.Equal("51", PhasingNameFixer.PhaseGroupKey("_51_Bridge_Works"));
            Assert.Equal("3", PhasingNameFixer.PhaseGroupKey("_03_Roads"));
            int number;
            Assert.True(PhasingNameFixer.TryReadPhaseGroup("_51a_Bridge_Works", out number));
            Assert.Equal(51, number);
            Assert.True(PlannerSceneModel.ReadsAsPhasingName("_51a_Bridge_Works"));
        }

        [Fact]
        public void AListedWordIsNoGroupNorTwoLetters()
        {
            Assert.Null(GroupPhase("_3D_Models"));
            Assert.Null(GroupPhase("_2d_Drawings"));
            Assert.Null(GroupPhase("_51ab_Works"));
            Assert.Equal("3|d", GroupPhase("_03d_Works"));
            Assert.Null(PlannerSchedule.ParsePhaseGroup("_3D_Models"));
            Assert.Null(PlannerSchedule.ParsePhaseGroup("_2d_Drawings"));
            Assert.Null(PlannerSchedule.ParsePhaseGroup("_51ab_Works"));
            Assert.Equal("_03d_Works", PlannerSchedule.ParsePhaseGroup("_03d_Works"));
            Assert.False(PlannerSceneModel.ReadsAsPhasingName("_3D_Models"));
        }

        // -------------------------------------------------------------------------------------------------------------
        // The Planner's layer list

        [Fact]
        public void TheListsIdColumnReadsLetters()
        {
            Assert.Equal(Full, PlannerLayerIdKey.FromText("51a_01c_12d"));
            Assert.Equal(Full, PlannerLayerIdKey.FromText(" 51A_1C_12D "));
            Assert.Equal("51a_01c_12d", PlannerLayerIdKey.FromText("51A_1C_12D").ToString());
            Assert.Equal(new PlannerLayerIdKey(51, "a", 1, null, null, null), PlannerLayerIdKey.FromText("51a_01"));
            Assert.Equal(Plain(51, 1, 100), PlannerLayerIdKey.FromText("51_01_100"));
            Assert.Equal(Full, PlannerLayerIdKey.FromName("51a_01c_12d_Span_17-08-26"));
            Assert.Null(PlannerLayerIdKey.FromText("51_01_3D"));   // a listed word is no sub-stage
            Assert.Null(PlannerLayerIdKey.FromText("51ab_01"));
            Assert.Null(PlannerLayerIdKey.FromText("51_01_12de"));
            Assert.Null(PlannerLayerIdKey.FromText("06a"));        // one number knows no letters
            Assert.Null(PlannerLayerIdKey.FromText("02_01.2a"));   // nor do the old sub-stages
            Assert.Equal(Plain(2, 1, 2), PlannerLayerIdKey.FromText("02_01.2"));
        }

        [Fact]
        public void TheListReadsThePlannersLetteredRows()
        {
            // As the Planner writes them: the ID with its letters, and each number's column holding the number with its letter.
            var text = ((char)0xFEFF).ToString() + TestCsv.Header + "\r\n"
                + "g,,_51_Bridge,Group,,,,,Bridge,,,,1\r\n"
                + "ga,,_51a_Bridge_Works,Group,,,,,Bridge_Works,,,,2\r\n"
                + "l1,g,51_01_Deck,Layer,51_01,51,1,,Deck,2026-09-18,2026-10-23,,3\r\n"
                + "l2,ga,51a_01_Deck_Night,Layer,51a_01,51a,1,,Deck_Night,2026-09-18,2026-10-23,,4\r\n"
                + "l3,ga,51a_01c_12d_Span,Layer,51a_01c_12d,51a,1c,12d,Span,,,Yes,5\r\n"
                + "l4,g,51_01c_Parapet,Layer,51_01c,51,1c,,Parapet,,,Yes,6\r\n"
                + "l5,g,51_01_3D_Survey,Layer,51_01_3,51,1,3,D_Survey,,,Yes,7\r\n"
                + "l6,ga,51A_01_Deck_Again,Layer,51a_01,51a,1,,Deck_Again,,,Yes,8\r\n";
            var list = PlannerLayerList.Parse(text);

            Assert.True(list.Usable);
            foreach (var row in list.Rows.Take(6))
            {
                Assert.Empty(row.Problems);
                Assert.Empty(row.Notes);
            }
            Assert.Null(list.Rows[1].IdKey);
            Assert.Equal(Plain(51, 1), list.Rows[2].IdKey);
            // A lettered layer and its plain twin are two rows, not the same layer ID.
            Assert.Equal(new PlannerLayerIdKey(51, "a", 1, null, null, null), list.Rows[3].IdKey);
            Assert.Equal(Full, list.Rows[4].IdKey);
            Assert.Equal("51a", list.Rows[4].Phase);
            Assert.Equal("1c", list.Rows[4].Stage);
            Assert.Equal("12d", list.Rows[4].SubStage);
            Assert.Equal(new PlannerLayerIdKey(51, null, 1, "c", null, null), list.Rows[5].IdKey);
            // An ID column that is not the ID the name carries is not used: 51_01_3D_Survey is layer 51_01, named 3D_Survey,
            // which line 4 has already.
            Assert.Null(list.Rows[6].IdKey);
            Assert.Equal("its ID 51_01_3 is not the ID its name carries (51_01), so it is not used to find the layer in the scene", list.Rows[6].Notes.Single());
            Assert.Equal("line 4 has the same layer ID, 51_01 (no two layers may share an ID: give one of the folders another ID in the Planner)", list.Rows[6].Problems.Single());
            // In capitals it is the same ID.
            Assert.Equal("line 5 has the same layer ID, 51a_01 (no two layers may share an ID: give one of the folders another ID in the Planner)", list.Rows[7].Problems.Single());
            Assert.Equal(2, list.RowsWithProblems);
        }

        // -------------------------------------------------------------------------------------------------------------
        // Add layer

        private static PlannerNewLayer NewLayer(int phase, string phaseLetter, int stage, string stageLetter, int? sub, string subLetter, string name)
        {
            return new PlannerNewLayer
            {
                Kind = PlannerLayerKind.Layer, Phase = phase, PhaseLetter = phaseLetter, Stage = stage, StageLetter = stageLetter, SubStage = sub, SubLetter = subLetter, Name = name
            };
        }

        private static PlannerNewLayer NewGroup(int phase, string letter, string name)
        {
            return new PlannerNewLayer { Kind = PlannerLayerKind.Group, Phase = phase, PhaseLetter = letter, Name = name };
        }

        private static string Composed(PlannerNewLayer spec)
        {
            string problem;
            var name = PlannerAddLayer.Compose(spec, out problem);
            Assert.True(name != null, problem);
            return name;
        }

        private static string Refused(PlannerNewLayer spec)
        {
            string problem;
            Assert.Null(PlannerAddLayer.Compose(spec, out problem));
            return problem;
        }

        [Fact]
        public void AddLayerTakesALetterAfterEachNumberAndWritesItSmall()
        {
            Assert.Equal("51a_01c_12d_Deck", Composed(NewLayer(51, "a", 1, "c", 12, "d", "Deck")));
            Assert.Equal("51a_01c_12d_Deck", Composed(NewLayer(51, "A", 1, "C", 12, "D", "Deck")));
            Assert.Equal("51a_01c_12d", PlannerAddLayer.Id(NewLayer(51, "A", 1, "C", 12, "D", "Deck")));
            Assert.Equal("06b_05_Gates", Composed(NewLayer(6, "b", 5, null, null, null, "Gates")));
            Assert.Equal("06_05b_Gates", Composed(NewLayer(6, "", 5, " b ", null, null, "Gates")));
            Assert.Equal("06_05_2b_Gates", Composed(NewLayer(6, null, 5, null, 2, "b", "Gates")));
            Assert.Equal("06_05_Gates", Composed(NewLayer(6, null, 5, null, null, "b", "Gates"))); // no sub-stage: its letter is not asked for
            Assert.Equal("_51a_Bridge_Works", Composed(NewGroup(51, "A", "Bridge Works")));
            Assert.Equal("_03d_Works", Composed(NewGroup(3, "d", "Works")));
            Assert.Equal("_03_Works", Composed(NewGroup(3, null, "Works")));
            // Each reads back as the layer meant, with nothing to say about it.
            var parsed = PlannerNaming.ParseLayerNameV2("51a_01c_12d_Deck");
            Assert.Equal("51a_01c_12d_Deck", parsed.Label);
            Assert.Empty(parsed.Issues);

            // Anything but one letter a to z is refused, plainly.
            Assert.Equal("the phase can wear one letter, a to z, and \"ab\" is not one: leave the box after the number empty, or give it one letter",
                Refused(NewLayer(51, "ab", 1, null, null, null, "Deck")));
            Assert.Contains("the stage can wear one letter, a to z, and \"1\" is not one", Refused(NewLayer(51, null, 1, "1", null, null, "Deck")));
            Assert.Contains("the sub-stage can wear one letter, a to z, and \"-\" is not one", Refused(NewLayer(51, null, 1, null, 2, "-", "Deck")));
            var accented = ((char)0xE9).ToString();
            Assert.Contains("the phase can wear one letter, a to z, and \"" + accented + "\" is not one", Refused(NewGroup(51, accented, "Works")));
        }

        [Fact]
        public void AddLayerRefusesASubStageWrittenAsAListedWord()
        {
            foreach (var number in new[] { 2, 3, 4 })
            {
                var problem = Refused(NewLayer(51, null, 1, null, number, "D", "Survey"));
                Assert.StartsWith("a sub-stage cannot be " + number + "d: the Planner never reads 2D, 3D, 4D as a number of a layer ID", problem);
            }
            // Only the word itself: another number, another letter, or a place written with a zero in front.
            Assert.Equal("51_01_13d_Survey", Composed(NewLayer(51, null, 1, null, 13, "d", "Survey")));
            Assert.Equal("51_01_3e_Survey", Composed(NewLayer(51, null, 1, null, 3, "e", "Survey")));
            Assert.Equal("51_01_5d_Survey", Composed(NewLayer(51, null, 1, null, 5, "d", "Survey")));
            Assert.Equal("03d_03d_Survey", Composed(NewLayer(3, "d", 3, "d", null, null, "Survey")));
            // And a name may start with the word after a two-number ID, as it keeps it.
            Assert.Equal("51_01_3D_Survey", Composed(NewLayer(51, null, 1, null, null, null, "3D Survey")));
            // A name led by a number and a letter would be read as the sub-stage.
            Assert.Equal("the name 51_01_2a_Deck does not read back with the ID 51_01 (it reads as 51_01_2a): the name must not start with a number",
                Refused(NewLayer(51, null, 1, null, null, null, "2a Deck")));
        }

        [Fact]
        public void AddLayerTakesALetteredIdAndPhaseForAnotherThanThePlainOne()
        {
            // The scene has _01_Zone and layer 01_02 in it.
            var scene = PlannerScheduleV2Tests.Scene();
            Assert.Contains("has the ID 01_02 already", PlannerAddLayer.Plan(scene.Snapshot, "_01_Zone", NewLayer(1, null, 2, null, null, null, "Other"), null, null).Problem);
            var plan = PlannerAddLayer.Plan(scene.Snapshot, "_01_Zone", NewLayer(1, null, 2, "A", null, null, "Other"), null, null);
            Assert.Null(plan.Problem);
            Assert.Equal("01_02a_Other", plan.LayerName);
            Assert.Equal("01_02a", plan.Added.Id);
            Assert.Equal("Other", plan.Added.Name);
            // A layer added before with that very ID keeps it, in any capitals.
            var list = TestCsv.List(TestCsv.Row("g5", null, "_05a_Zone5_Night"), TestCsv.Row("l5", "g5", "05a_01_Later"));
            Assert.Contains("the Planner's list has the ID 05a_01 already", PlannerAddLayer.Plan(scene.Snapshot, "_01_Zone", NewLayer(5, "A", 1, null, null, null, "Sooner"), list, null).Problem);
            Assert.Null(PlannerAddLayer.Plan(scene.Snapshot, "_01_Zone", NewLayer(5, null, 1, null, null, null, "Sooner"), list, null).Problem);

            // A phase group: phase 1a is another phase than 1, and belongs to one group as any phase does.
            Assert.Contains("the phasing tree has a group of phase 1 already (_01_Zone)", PlannerAddLayer.Plan(scene.Snapshot, null, NewGroup(1, null, "Max Works"), null, null).Problem);
            var group = PlannerAddLayer.Plan(scene.Snapshot, null, NewGroup(1, "a", "Max Works"), null, null);
            Assert.Null(group.Problem);
            Assert.Equal("_01a_Max_Works", group.LayerName);
            Assert.Contains("the Planner's list has a group of phase 5a already (_05a_Zone5_Night)", PlannerAddLayer.Plan(scene.Snapshot, null, NewGroup(5, "A", "Max Works"), list, null).Problem);
            Assert.Null(PlannerAddLayer.Plan(scene.Snapshot, null, NewGroup(5, null, "Max Works"), list, null).Problem);
        }

        // -------------------------------------------------------------------------------------------------------------
        // Clean up scene graph

        private const string Root = "Work_Phasing";

        private static TestScene Phasing(out PlannerSceneNode root, params string[] groups)
        {
            var scene = new TestScene();
            root = scene.Unit(Root, null, null);
            foreach (var group in groups)
            {
                scene.Unit(group, Root, root);
            }
            return scene;
        }

        [Fact]
        public void CleanUpMovesALayerIntoTheGroupOfItsOwnPhaseLetterAndAll()
        {
            PlannerSceneNode root;
            var scene = Phasing(out root, "_51_Bridge", "_51a_Bridge_Works");
            var plain = scene.Unit("51_01_Deck_17-10-26", Root, root);
            scene.Object("IN_Kerb", plain, "51_01_Deck_17-10-26");
            var lettered = scene.Unit("51a_01_Deck_Night_18-10-26", Root, root);
            scene.Object("IN_Barrier_RM_51a_02", lettered, "51a_01_Deck_Night_18-10-26");
            var capital = scene.Unit("51A_02 Parapet_TBC", Root, root);
            var stray = scene.Unit("52a_01_Lights", Root, root);
            var plan = PlannerCleanUp.Plan(scene.Snapshot, PhasingNameFixer.DefaultWordFixes());
            var result = plan.Resolve(null);

            var after = result.ApplyTo(scene.Snapshot);
            Func<PlannerSceneNode, PlannerSceneNode> now = n => after.Nodes.Single(x => x.Key == n.Key);
            Assert.Equal("51_01_Deck", now(plain).Name);
            Assert.Equal(scene.Find("_51_Bridge").Key, now(plain).ParentKey);
            Assert.Equal("51a_01_Deck_Night", now(lettered).Name);
            Assert.Equal(scene.Find("_51a_Bridge_Works").Key, now(lettered).ParentKey);
            // A capital letter is written small, and a space after the ID becomes its underscore.
            Assert.Equal("51a_02_Parapet", now(capital).Name);
            Assert.Equal(scene.Find("_51a_Bridge_Works").Key, now(capital).ParentKey);
            Assert.Equal("_51a_Bridge_Works", after.Layers.Single(l => l.Name == "51a_01_Deck_Night").ParentName);
            Assert.Equal("_51_Bridge", after.Layers.Single(l => l.Name == "51_01_Deck").ParentName);
            // A phase with no group of its own stays under the root, and is told which group it wants.
            Assert.Equal(root.Key, now(stray).ParentKey);
            Assert.Contains(result.Rows, r => r.Status == PlannerCleanUpStatus.Check && r.CurrentName == "52a_01_Lights" && r.Why.Contains("a layer of phase 52a, but there is no group _52a_<name>"));
            Assert.Equal(new[] { "51_01", "51a_01", "51a_02", "52a_01" }, plan.Layers.Select(l => l.Id).ToArray());
            // The groups keep their names, and the objects their tags: a reference to a lettered layer reads back as it was.
            Assert.DoesNotContain(result.NodeRenames, r => r.NewName.StartsWith("_51", StringComparison.Ordinal));
            Assert.Contains(after.Nodes, n => n.Name == "IN_Barrier_RM_51a_02");
        }

        [Fact]
        public void CleanUpListsALayerFiledInTheGroupOfItsPlainOrLetteredTwin()
        {
            PlannerSceneNode root;
            var scene = Phasing(out root, "_51_Bridge", "_51a_Bridge_Works");
            scene.Unit("51a_01_Deck_Night", "_51_Bridge", scene.Find("_51_Bridge"));
            scene.Unit("51a_02_Parapet", "_51a_Bridge_Works", scene.Find("_51a_Bridge_Works"));
            var result = PlannerCleanUp.Plan(scene.Snapshot, PhasingNameFixer.DefaultWordFixes()).Resolve(null);

            Assert.Empty(result.NodeMoves);
            var check = Assert.Single(result.Rows, r => r.Status == PlannerCleanUpStatus.Check && r.CurrentName == "51a_01_Deck_Night");
            Assert.Contains("a layer of phase 51a in _51_Bridge, a group of phase 51, where the Planner files it too; if it belongs to phase 51a, move it into _51a_Bridge_Works by hand", check.Why);
            Assert.DoesNotContain(result.Rows, r => r.Status == PlannerCleanUpStatus.Check && r.CurrentName == "51a_02_Parapet");
        }

        [Fact]
        public void AnOldTagNeverNamesALetteredLayer()
        {
            // A Ph/St tag writes no letter: Ph51_St01 is layer 51_01, its own layer here, and never 51a_01 or 51_01a.
            PlannerSceneNode root;
            var scene = Phasing(out root, "_51_Bridge", "_51a_Bridge_Works");
            var plain = scene.Unit("51_01_Deck_17-10-26", "_51_Bridge", scene.Find("_51_Bridge"));
            scene.Object("Ph51_St01_IN_Kerb", plain, "51_01_Deck_17-10-26");
            scene.Object("Ph51_St02_IN_Post_Ph51_St01_RM", plain, "51_01_Deck_17-10-26");
            var night = scene.Unit("51a_01_Deck_Night_18-10-26", "_51a_Bridge_Works", scene.Find("_51a_Bridge_Works"));
            scene.Object("Ph51_St01_IN_Barrier", night, "51a_01_Deck_Night_18-10-26");
            scene.Unit("51_01a_Deck_Late_19-10-26", "_51_Bridge", scene.Find("_51_Bridge"));
            var other = scene.Unit("51_02_Parapet_20-10-26", "_51_Bridge", scene.Find("_51_Bridge"));
            scene.Object("Ph51_St02_IN_Rail_Ph51_St01_RM", other, "51_02_Parapet_20-10-26");
            var plan = PlannerCleanUp.Plan(scene.Snapshot, PhasingNameFixer.DefaultWordFixes());
            // An old tag on an object in a lettered layer names the plain layer, so it is asked about, never guessed.
            var asked = Assert.Single(plan.Questions, q => q.CurrentName == "Ph51_St01_IN_Barrier");
            Assert.Equal("its leading tag Ph51_St01_IN names layer 51_01, but it sits under the helper of 51a_01", asked.Why);
            var result = plan.Resolve(null);
            var names = result.ApplyTo(scene.Snapshot).Nodes.Select(n => n.Name).ToList();

            Assert.Contains("IN_Kerb", names);
            Assert.Contains("IN_Rail_RM_51_01", names);
            Assert.Contains("Ph51_St01_IN_Barrier", names); // waits for its answer
            Assert.Contains("51a_01_Deck_Night", names);    // its layer is cleaned like any other
            Assert.DoesNotContain(names, n => n.Contains("_RM_51a_01") || n.Contains("_RM_51_01a"));
        }

        // -------------------------------------------------------------------------------------------------------------
        // The old names: Fix phasing names' plan and the export's naming check

        [Fact]
        public void TheOldNamesFixLeavesALetteredLayerAsItIs()
        {
            // A Ph/St tag cannot write a letter, so a lettered layer is no layer of the old names: it is listed, never
            // renumbered or moved, and the group of a lettered phase is never the home of a plain layer.
            Assert.Null(PhasingNameFixer.ReadLayerId("51a_01_Deck_17-08-26"));
            Assert.Null(PhasingNameFixer.ReadLayerId("51_01c_Deck_17-08-26"));
            Assert.Null(PhasingNameFixer.ReadLayerId("51_01_2a_Deck_17-08-26"));
            Assert.Equal(51, PhasingNameFixer.ReadLayerId("51_01_3D_Survey_17-08-26").Phase);
            Assert.Null(PhasingNameFixer.ReadLayerId("51_01_3D_Survey_17-08-26").Split);
            Assert.Equal("51a_01c_12d", PhasingNameFixer.PlannerIdText(PlannerNaming.ParseLayerName("51A_1C_12D_Deck")));

            var scene = new FixerScene();
            var top = scene.Add("Road_Phasing", null, true);
            var bridge = scene.Add("_51_Bridge", top, true);
            var works = scene.Add("_51a_Bridge_Constraction", top, true);
            var plain = scene.Add("51_01_Deck_17-08-26", top, true);
            scene.Add("Ph51_St01_IN_Kerb", plain);
            var lettered = scene.Add("51a_01_Deck_Night_18-08-26", top, true);
            scene.Add("Ph51_St01_IN_Barrier", lettered);
            var plan = scene.Plan();

            var move = Assert.Single(plan.NodeMoves);
            Assert.Equal(plain, move.Key);
            Assert.Equal(bridge, move.ToParentKey);
            Assert.Contains(plan.NodeRenames, r => r.Key == works && r.NewName == "_51a_Bridge_Construction");
            var check = Assert.Single(plan.Rows, r => r.Status == PhasingFixStatus.Check && r.CurrentName == "51a_01_Deck_Night_18-08-26");
            Assert.Equal("its layer ID wears a letter (51a_01), which a Ph/St tag cannot name; left as it is", check.WhatChanged);
            Assert.DoesNotContain(plan.NodeRenames, r => r.Key == lettered);
        }

        [Fact]
        public void TheOldNamesCheckSaysNoTagNamesALetteredLayer()
        {
            const string group = "51a_01_Deck_Night_17-08-26_18-09-26";
            var report = PlannerNamingValidator.Validate(new[]
            {
                new SceneNodeInfo { Name = group, IsMesh = false },
                new SceneNodeInfo { Name = "Ph51_St01_IN_Kerb", IsMesh = true, Ancestors = new List<string> { group } }
            }, Today);
            Assert.Contains(report.Issues, i => i.Severity == NamingSeverity.Warning
                && i.Message.StartsWith("Group '" + group + "' has a letter in its layer ID (51a_01), which a Ph/St tag cannot name", StringComparison.Ordinal));
        }
    }
}
