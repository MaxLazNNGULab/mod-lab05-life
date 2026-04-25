using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using cli_life;
using Xunit;

namespace LifeTests
{
    public class CellTests
    {
        private static Cell MakeCell(bool alive, int liveCount)
        {
            var cell = new Cell { IsAlive = alive };
            for (int i = 0; i < 8; i++)
                cell.neighbors.Add(new Cell { IsAlive = i < liveCount });
            return cell;
        }

        private static void Tick(Cell cell)
        {
            cell.DetermineNextLiveState();
            cell.Advance();
        }

        [Fact]
        public void LiveCell_2Neighbors_Survives()
        {
            var c = MakeCell(true, 2);
            Tick(c);
            Assert.True(c.IsAlive);
        }

        [Fact]
        public void LiveCell_3Neighbors_Survives()
        {
            var c = MakeCell(true, 3);
            Tick(c);
            Assert.True(c.IsAlive);
        }

        [Fact]
        public void LiveCell_1Neighbor_Dies()
        {
            var c = MakeCell(true, 1);
            Tick(c);
            Assert.False(c.IsAlive);
        }

        [Fact]
        public void LiveCell_4Neighbors_Dies()
        {
            var c = MakeCell(true, 4);
            Tick(c);
            Assert.False(c.IsAlive);
        }

        [Fact]
        public void LiveCell_0Neighbors_Dies()
        {
            var c = MakeCell(true, 0);
            Tick(c);
            Assert.False(c.IsAlive);
        }

        [Fact]
        public void DeadCell_3Neighbors_BecomesAlive()
        {
            var c = MakeCell(false, 3);
            Tick(c);
            Assert.True(c.IsAlive);
        }

        [Fact]
        public void DeadCell_2Neighbors_StaysDead()
        {
            var c = MakeCell(false, 2);
            Tick(c);
            Assert.False(c.IsAlive);
        }

        [Fact]
        public void DeadCell_4Neighbors_StaysDead()
        {
            var c = MakeCell(false, 4);
            Tick(c);
            Assert.False(c.IsAlive);
        }
    }

    public class BoardTests
    {
        [Fact]
        public void CountAlive_TwoCells_ReturnsTwo()
        {
            var b = new Board(10, 10, 1, 0.0);
            b.Cells[1, 1].IsAlive = true;
            b.Cells[8, 8].IsAlive = true;
            Assert.Equal(2, b.CountAlive());
        }

        [Fact]
        public void ZeroDensity_NoCellsAlive()
        {
            var b = new Board(10, 10, 1, 0.0);
            Assert.Equal(0, b.CountAlive());
        }

        [Fact]
        public void FullDensity_AllCellsAlive()
        {
            var b = new Board(10, 10, 1, 1.0);
            Assert.Equal(100, b.CountAlive());
        }

        [Fact]
        public void Dimensions_AreCorrect()
        {
            var b = new Board(50, 20, 1, 0.0);
            Assert.Equal(50, b.Columns);
            Assert.Equal(20, b.Rows);
        }

        [Fact]
        public void SaveLoad_RestoresState()
        {
            var b = new Board(10, 10, 1, 0.0);
            b.Cells[3, 4].IsAlive = true;
            b.Cells[7, 2].IsAlive = true;

            string path = Path.GetTempFileName();
            try
            {
                b.SaveToFile(path);
                var loaded = Board.LoadFromFile(path);
                Assert.Equal(b.CountAlive(), loaded.CountAlive());
                Assert.True(loaded.Cells[3, 4].IsAlive);
                Assert.True(loaded.Cells[7, 2].IsAlive);
                Assert.False(loaded.Cells[0, 0].IsAlive);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void GetGroups_TwoIsolatedCells_TwoGroups()
        {
            var b = new Board(20, 20, 1, 0.0);
            b.Cells[1, 1].IsAlive  = true;
            b.Cells[15, 15].IsAlive = true;
            var groups = b.GetGroups();
            Assert.Equal(2, groups.Count);
        }

        [Fact]
        public void GetGroups_ThreeConnected_OneGroup()
        {
            var b = new Board(20, 20, 1, 0.0);
            b.Cells[5, 5].IsAlive = true;
            b.Cells[6, 5].IsAlive = true;
            b.Cells[7, 5].IsAlive = true;
            var groups = b.GetGroups();
            Assert.Single(groups);
            Assert.Equal(3, groups[0].Count);
        }

        [Fact]
        public void Blinker_OscillatesPeriod2()
        {
            var b = new Board(10, 10, 1, 0.0);
            b.Cells[3, 5].IsAlive = true;
            b.Cells[4, 5].IsAlive = true;
            b.Cells[5, 5].IsAlive = true;

            b.Advance();

            Assert.True(b.Cells[4, 4].IsAlive);
            Assert.True(b.Cells[4, 5].IsAlive);
            Assert.True(b.Cells[4, 6].IsAlive);
            Assert.False(b.Cells[3, 5].IsAlive);
            Assert.False(b.Cells[5, 5].IsAlive);
        }

        [Fact]
        public void Block_IsStillLife()
        {
            var b = new Board(10, 10, 1, 0.0);
            b.Cells[4, 4].IsAlive = true;
            b.Cells[5, 4].IsAlive = true;
            b.Cells[4, 5].IsAlive = true;
            b.Cells[5, 5].IsAlive = true;

            b.Advance();

            Assert.Equal(4, b.CountAlive());
            Assert.True(b.Cells[4, 4].IsAlive);
            Assert.True(b.Cells[5, 5].IsAlive);
        }

        [Fact]
        public void TorusTopology_WrapsCorrectly()
        {
            var b = new Board(10, 10, 1, 0.0);
            b.Cells[9, 9].IsAlive = true;
            b.Cells[9, 0].IsAlive = true;
            b.Cells[0, 9].IsAlive = true;

            b.Advance();

            Assert.True(b.Cells[0, 0].IsAlive);
        }

        [Fact]
        public void EmptyBoard_RemainsEmpty()
        {
            var b = new Board(10, 10, 1, 0.0);
            b.Advance();
            Assert.Equal(0, b.CountAlive());
        }
    }

    public class PatternMatcherTests
    {
        [Fact]
        public void Identify_Block()
        {
            var group = new List<(int, int)> { (0,0),(1,0),(0,1),(1,1) };
            Assert.Equal("Block", PatternMatcher.Identify(group));
        }

        [Fact]
        public void Identify_BlinkerHorizontal()
        {
            var group = new List<(int, int)> { (0,0),(1,0),(2,0) };
            Assert.Equal("Blinker", PatternMatcher.Identify(group));
        }

        [Fact]
        public void Identify_BlinkerVertical()
        {
            var group = new List<(int, int)> { (0,0),(0,1),(0,2) };
            Assert.Equal("Blinker", PatternMatcher.Identify(group));
        }

        [Fact]
        public void Identify_Beehive()
        {
            var group = new List<(int, int)> { (1,0),(2,0),(0,1),(3,1),(1,2),(2,2) };
            Assert.Equal("Beehive", PatternMatcher.Identify(group));
        }

        [Fact]
        public void Identify_Unknown()
        {
            var group = new List<(int, int)> { (0,0),(2,0),(4,0) };
            Assert.Equal("Unknown", PatternMatcher.Identify(group));
        }
    }

    public class ConvergenceTrackerTests
    {
        [Fact]
        public void EmptyBoard_StabilizesQuickly()
        {
            var b   = new Board(10, 10, 1, 0.0);
            int gen = ConvergenceTracker.FindStableGen(b, 100, 5);
            Assert.True(gen > 0);
        }

        [Fact]
        public void Block_StabilizesQuickly()
        {
            var b = new Board(10, 10, 1, 0.0);
            b.Cells[4, 4].IsAlive = true;
            b.Cells[5, 4].IsAlive = true;
            b.Cells[4, 5].IsAlive = true;
            b.Cells[5, 5].IsAlive = true;
            int gen = ConvergenceTracker.FindStableGen(b, 100, 5);
            Assert.True(gen > 0);
        }

        [Fact]
        public void Experiment_ReturnsAllDensities()
        {
            double[] densities = { 0.1, 0.5, 0.9 };
            var res = ConvergenceTracker.Experiment(20, 20, 1, densities,
                runs: 3, maxGen: 100, windowSize: 5);
            Assert.Equal(3, res.Count);
            foreach (var d in densities)
                Assert.True(res.ContainsKey(d));
        }
    }

    public class SimConfigTests
    {
        [Fact]
        public void DefaultValues_AreCorrect()
        {
            var s = new SimConfig();
            Assert.Equal(50, s.Width);
            Assert.Equal(20, s.Height);
            Assert.Equal(1,  s.CellSize);
            Assert.Equal(0.5, s.Density);
        }

        [Fact]
        public void Load_FileNotFound_ReturnsDefaults()
        {
            var s = SimConfig.Load("no_such_file_abc.json");
            Assert.Equal(50, s.Width);
            Assert.Equal(20, s.Height);
        }

        [Fact]
        public void SaveLoad_RoundTrip()
        {
            var s = new SimConfig { Width = 80, Height = 40, CellSize = 2, Density = 0.3 };
            string path = Path.GetTempFileName();
            try
            {
                s.Save(path);
                var loaded = SimConfig.Load(path);
                Assert.Equal(80,  loaded.Width);
                Assert.Equal(40,  loaded.Height);
                Assert.Equal(2,   loaded.CellSize);
                Assert.Equal(0.3, loaded.Density, precision: 5);
            }
            finally { File.Delete(path); }
        }
    }
}