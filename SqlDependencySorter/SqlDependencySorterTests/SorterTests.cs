using Microsoft.VisualStudio.TestTools.UnitTesting;
using SqlDependencySorter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SqlDependencySorter.Tests
{
    [TestClass()]
    public class SorterTests
    {
        [TestMethod()]
        public void RunTest()
        {
            Setting setting = new Setting();
            setting.Directories.Add(@"D:\pro\VisualStudio\SqlDependencySorter\sql");
            setting.Pattern = "*.sql";

            Sorter.Run(setting);

            Assert.Fail();
        }
    }
}