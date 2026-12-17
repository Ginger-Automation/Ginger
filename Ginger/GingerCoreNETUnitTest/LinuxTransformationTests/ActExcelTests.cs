#region License
/*
Copyright © 2014-2026 European Support Limited

Licensed under the Apache License, Version 2.0 (the "License")
you may not use this file except in compliance with the License.
You may obtain a copy of the License at 

http://www.apache.org/licenses/LICENSE-2.0 

Unless required by applicable law or agreed to in writing, software
distributed under the License is distributed on an "AS IS" BASIS, 
WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied. 
See the License for the specific language governing permissions and 
limitations under the License. 
*/
#endregion

using amdocs.ginger.GingerCoreNET;
using Amdocs.Ginger.Common.InterfacesLib;
using Amdocs.Ginger.CoreNET.ActionsLib;
using Amdocs.Ginger.Repository;
using Amdocs.Ginger.CoreNET.Repository;
using Ginger.SolutionGeneral;
using GingerCore.Actions;
using GingerCoreNETUnitTest.RunTestslib;
using GingerTestHelper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;

namespace GingerCoreNETUnitTest.LinuxTransformationTests
{
    [TestClass]
    public class ActExcelTests
    {
        string excelPathRead = TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "Names.xlsx");
        string excelPathWrite = TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "NamesWrite.xlsx");
        string excelPathWriteTemp = TestResources.GetTempFile("NamesWriteTemp.xlsx");
        string csvPathTemp = TestResources.GetTempFile("ActExcelTemp.csv");
        [TestInitialize]
        public void TestInitialize()
        {
            WorkSpace.Init(new WorkSpaceEventHandler());
            WorkSpace.Instance.SolutionRepository = GingerSolutionRepository.CreateGingerSolutionRepository();
            File.Copy(excelPathWrite, excelPathWriteTemp, true);
            File.WriteAllText(csvPathTemp, "ID,Status,Description\r\n101,Ready,\"First row\"\r\n102,Pending,\"Second, row\"\r\n103,Ready,Third row");
            if (WorkSpace.Instance.Solution != null)
            {
                if (WorkSpace.Instance.Solution.SolutionOperations == null)
                {
                    WorkSpace.Instance.Solution.SolutionOperations = new SolutionOperations(WorkSpace.Instance.Solution);
                }
            }
            else
            {
                WorkSpace.Instance.Solution = new Solution();
                WorkSpace.Instance.Solution.SolutionOperations = new SolutionOperations(WorkSpace.Instance.Solution);
            }
        }

        [TestMethod]
        public void ReadExcelFirstRowTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "Names.xlsx"));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.AddNewReturnParams = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(actExcel.ActReturnValues.Count, 4);
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Actual).ToList()), "1,Mark,Cohen,2109 Fox Dr");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Param).ToList()), "ID,First,Last,Address");
        }
        [TestMethod]
        public void ReadExcelFirstRowWithFilterTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "Names.xlsx"));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Last='Cohen'");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.AddNewReturnParams = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Actual).ToList()), "1,Mark,Cohen,2109 Fox Dr");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Param).ToList()), "ID,First,Last,Address");
        }

        [TestMethod]
        public void ReadExcelAllRowsTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "Names.xlsx"));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Last='Bond'");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.AddNewReturnParams = true;
            actExcel.SelectAllRows = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Actual).ToList()), "3,Mike,Bond,AZ");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Path).ToList()), "1,1,1,1");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Param).ToList()), "ID,First,Last,Address");
        }
        [TestMethod]
        public void ReadExcelAllWithFilterRowsTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "Names.xlsx"));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Last='Cohen'");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.AddNewReturnParams = true;
            actExcel.SelectAllRows = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Actual).ToList()), "1,Mark,Cohen,2109 Fox Dr");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Path).ToList()), "1,1,1,1");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Param).ToList()), "ID,First,Last,Address");
        }
        [TestMethod]
        public void ReadExcelAllWithFilterUsingQuotesTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "Names.xlsx"));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "First=\"Mark\"");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.AddNewReturnParams = true;
            actExcel.SelectAllRows = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Actual).ToList()), "1,Mark,Cohen,2109 Fox Dr");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Path).ToList()), "1,1,1,1");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Param).ToList()), "ID,First,Last,Address");
        }
        [TestMethod]
        public void ReadExcelGetFormulaValueTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "Names.xlsx"));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "First='Con'");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.AddNewReturnParams = true;
            actExcel.SelectAllRows = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Actual).ToList()), "4,Con,Cat,ConCat");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Path).ToList()), "1,1,1,1");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Param).ToList()), "ID,First,Last,Address");
        }
        [TestMethod]
        public void ReadExcelAllWithFilterRowsSetDataTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(excelPathWriteTemp));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.PrimaryKeyColumn), "ID");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Last='Cohen'");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue("SetDataUsed", "First='Jhon'");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.AddNewReturnParams = true;
            actExcel.SelectAllRows = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Actual).ToList()), "1,Mark,Cohen,2109 Fox Dr,4,Adam,Cohen,NY");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Path).ToList()), "1,1,1,1,2,2,2,2");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Param).ToList()), "ID,First,Last,Address,ID,First,Last,Address");
        }
        [TestMethod]
        public void ReadCellDataExcelOneCellTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "Names.xlsx"));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "A2");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadCellData;
            actExcel.AddNewReturnParams = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(actExcel.ActReturnValues.Count, 1);
            Assert.AreEqual(actExcel.ActReturnValues[0].Actual, "1");
            Assert.AreEqual(actExcel.ActReturnValues[0].Param, "ID");
        }
        [TestMethod]
        public void ReadCellDataExcelAllCellTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "Names.xlsx"));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "B2:D4");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadCellData;
            actExcel.AddNewReturnParams = true;
            actExcel.SelectAllRows = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(actExcel.ActReturnValues.Count, 9);
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Actual).ToList()), "Mark,Cohen,2109 Fox Dr,Julia,Smith,LA,Mike,Bond,AZ");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Path).ToList()), "11,12,13,21,22,23,31,32,33");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Param).ToList()), "First,Last,Address,First,Last,Address,First,Last,Address");
        }
        [TestMethod]
        public void WriteExcelOneRowWithPKTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel
            {
                RunOnBusinessFlow = new GingerCore.BusinessFlow()
            };
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(excelPathWriteTemp));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Last='Cohen'");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.PrimaryKeyColumn), "ID");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ColMappingRules), "First='Marco'");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.WriteData;

            //Act
            actExcel.Execute();

            //Assert
            IExcelOperations excelOperations = new ExcelNPOIOperations();
            DataTable dt = excelOperations.ReadData(excelPathWriteTemp, actExcel.SheetName, actExcel.SelectRowsWhere, false, actExcel.HeaderRowNum);
            Assert.AreEqual(string.Join(',', dt.Rows[0].ItemArray.Select(x => x).ToList()), "1,Marco,Cohen,2109 Fox Dr");
        }
        [TestMethod]
        public void WriteExcelMultiRowsWithFilterTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel
            {
                RunOnBusinessFlow = new GingerCore.BusinessFlow()
            };
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(excelPathWriteTemp));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Last='Cohen'");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ColMappingRules), "First='Simon'");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.WriteData;
            actExcel.SelectAllRows = true;

            //Act
            actExcel.Execute();

            //Assert
            IExcelOperations excelOperations = new ExcelNPOIOperations();
            DataTable dt = excelOperations.ReadData(excelPathWriteTemp, actExcel.SheetName, actExcel.SelectRowsWhere, actExcel.SelectAllRows, actExcel.HeaderRowNum);
            string actual = "";
            foreach (DataRow dr in dt.Rows)
            {
                string current = string.Join(',', dr.ItemArray.Select(x => x).ToList());
                actual = string.Join(',', actual, current);
            }
            Assert.AreEqual(actual.TrimStart(','), "1,Simon,Cohen,2109 Fox Dr,4,Simon,Cohen,NY");
        }

        [TestMethod]
        public void ReadExcelFirstRowWithLongDigitsTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "LongDigitsTesting.xlsx"));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.AddNewReturnParams = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(actExcel.ActReturnValues.Count, 2);
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Actual).ToList()), "30465673520871400000,758480194459400");
            Assert.AreEqual(string.Join(',', actExcel.ActReturnValues.Select(x => x.Param).ToList()), "SIM,IMEI");
        }

        [TestMethod]
        public void ReadCellDataExcelOneCellWithLongDigitsTest()
        {
            //Arrange            
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName),
                TestResources.GetTestResourcesFile(@"Excel" + Path.DirectorySeparatorChar + "LongDigitsTesting.xlsx"));
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SheetName), "Sheet1");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "A2");
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadCellData;
            actExcel.AddNewReturnParams = true;

            //Act
            actExcel.Execute();

            //Assert
            Assert.AreEqual(actExcel.ActReturnValues.Count, 1);
            Assert.AreEqual(actExcel.ActReturnValues[0].Actual, "30465673520871400000");
            Assert.AreEqual(actExcel.ActReturnValues[0].Param, "SIM");
        }

        [TestMethod]
        public void ReadCSVFirstRowTest()
        {
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), csvPathTemp);
            actExcel.FileType = ActExcel.eFileType.CSV;
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.AddNewReturnParams = true;

            actExcel.Execute();

            var actualReturnValues = actExcel.ActReturnValues
                .Where(returnValue => returnValue.Actual != null)
                .ToList();
            Assert.AreEqual("101,Ready,First row", string.Join(',', actualReturnValues.Select(x => x.Actual)));
            Assert.AreEqual("ID,Status,Description", string.Join(',', actualReturnValues.Select(x => x.Param)));
        }

        [TestMethod]
        public void ReadCSVAllRowsWithFilterTest()
        {
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), csvPathTemp);
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Status='Ready'");
            actExcel.FileType = ActExcel.eFileType.CSV;
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.SelectAllRows = true;
            actExcel.AddNewReturnParams = true;

            actExcel.Execute();

            var actualReturnValues = actExcel.ActReturnValues
                .Where(returnValue => returnValue.Actual != null)
                .ToList();
            Assert.AreEqual(6, actualReturnValues.Count);
            Assert.AreEqual("101,Ready,First row,103,Ready,Third row", string.Join(',', actualReturnValues.Select(x => x.Actual)));
        }

        [TestMethod]
        public void WriteCSVFilteredRowTest()
        {
            ActExcel actExcel = new ActExcel
            {
                RunOnBusinessFlow = new GingerCore.BusinessFlow()
            };
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), csvPathTemp);
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "ID='101'");
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ColMappingRules), "Status='Complete'");
            actExcel.FileType = ActExcel.eFileType.CSV;
            actExcel.ExcelActionType = ActExcel.eExcelActionType.WriteData;

            actExcel.Execute();

            ICSVOperations csvOperations = new CSVOperations();
            DataTable data = csvOperations.CSVReadData(csvPathTemp, "ID='101'", false, "1", ",");
            Assert.AreEqual("Complete", data.Rows[0]["Status"]);
        }

        [TestMethod]
        public void WriteCSVUsesSelectRowsWhereAsDuplicateRowCriteriaTest()
        {
            string duplicateCsvPath = TestResources.GetTempFile("ActExcelDuplicateTemp.csv");
            File.WriteAllText(
                duplicateCsvPath,
                "Name,HEX,RGB\r\nBlack,ABCDE,\"rgb(0,0,0)\"\r\nBlack,123456,\"rgb(1,1,1)\"");

            try
            {
                ActExcel actExcel = new ActExcel
                {
                    RunOnBusinessFlow = new GingerCore.BusinessFlow()
                };
                actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), duplicateCsvPath);
                actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Name='Black' AND HEX='ABCDE'");
                actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ColMappingRules), "HEX='MNOP'");
                actExcel.FileType = ActExcel.eFileType.CSV;
                actExcel.ExcelActionType = ActExcel.eExcelActionType.WriteData;
                actExcel.SelectAllRows = true;

                actExcel.Execute();

                DataTable data = new CSVOperations().CSVReadData(duplicateCsvPath, null, true, "1", ",");
                Assert.AreEqual("MNOP", data.Rows[0]["HEX"]);
                Assert.AreEqual("123456", data.Rows[1]["HEX"]);
            }
            finally
            {
                if (File.Exists(duplicateCsvPath))
                {
                    File.Delete(duplicateCsvPath);
                }
            }
        }

        [TestMethod]
        public void ReadCSVWithQuotedDelimiterTest()
        {
            ICSVOperations csvOperations = new CSVOperations();

            DataTable data = csvOperations.CSVReadData(csvPathTemp, "ID='102'", false, "1", ",");

            Assert.AreEqual("Second, row", data.Rows[0]["Description"]);
        }

        [TestMethod]
        public void ReadCSVFilteredRowWithCellAddressTest()
        {
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), csvPathTemp);
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Status='Ready'");
            actExcel.FileType = ActExcel.eFileType.CSV;
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.PullCellAddress = true;
            actExcel.AddNewReturnParams = true;

            actExcel.Execute();

            Assert.IsTrue(string.IsNullOrEmpty(actExcel.Error), actExcel.Error);
            Assert.AreEqual(
                "C2",
                actExcel.ReturnValues
                    .Last(returnValue => returnValue.Param == "Description_CellAddress" && returnValue.Actual != null)
                    .Actual);
            Assert.IsTrue(actExcel.ReturnValues.Any(returnValue => returnValue.Param == "Description"));
            Assert.IsTrue(actExcel.ReturnValues.Any(returnValue => returnValue.Param == "Description_CellAddress"));
        }

        [TestMethod]
        public void ReadAndWriteCSVWithAndOrColumnNamesTest()
        {
            string keywordColumnsCsvPath = TestResources.GetTempFile("ActExcelKeywordColumnsTemp.csv");
            File.WriteAllText(
                keywordColumnsCsvPath,
                "city,AND,OR\r\nNashville,abcd,pqrs\r\nAustin,wxyz,mnop\r\n");

            try
            {
                ICSVOperations csvOperations = new CSVOperations();

                DataTable readByAnd = csvOperations.CSVReadData(keywordColumnsCsvPath, "and='abcd'", true, "1", ",");
                Assert.AreEqual(1, readByAnd.Rows.Count);
                Assert.AreEqual("Nashville", readByAnd.Rows[0]["city"]);

                DataTable readByCombined = csvOperations.CSVReadData(keywordColumnsCsvPath, "AND='abcd' and or = 'pqrs'", true, "1", ",");
                Assert.AreEqual(1, readByCombined.Rows.Count);
                Assert.AreEqual("Nashville", readByCombined.Rows[0]["city"]);

                bool updated = csvOperations.CSVWriteData(
                    keywordColumnsCsvPath,
                    "AND='abcd'",
                    [System.Tuple.Create<string, object>("city", "mumbai")],
                    "1",
                    ",",
                    true);

                Assert.IsTrue(updated);

                DataTable afterUpdate = csvOperations.CSVReadData(keywordColumnsCsvPath, "or='pqrs'", true, "1", ",");
                Assert.AreEqual(1, afterUpdate.Rows.Count);
                Assert.AreEqual("mumbai", afterUpdate.Rows[0]["city"]);
            }
            finally
            {
                if (File.Exists(keywordColumnsCsvPath))
                {
                    File.Delete(keywordColumnsCsvPath);
                }
            }
        }

        [TestMethod]
        public void ReadCSVUnsetFileTypeFallsBackToCSVTest()
        {
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), csvPathTemp);
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.AddNewReturnParams = true;

            actExcel.Execute();

            Assert.IsTrue(string.IsNullOrEmpty(actExcel.Error), actExcel.Error);
            var actualReturnValues = actExcel.ActReturnValues.Where(rv => rv.Actual != null).ToList();
            Assert.AreEqual("101,Ready,First row", string.Join(',', actualReturnValues.Select(x => x.Actual)));
            Assert.IsTrue(actExcel.ReturnValues.All(rv => string.IsNullOrEmpty(rv.Expected)));
            actExcel.ClearUnUsedReturnParams();
            Assert.AreEqual(3, actExcel.ReturnValues.Count);
            Assert.AreEqual("101,Ready,First row", string.Join(',', actExcel.ReturnValues.Select(rv => rv.SimulatedActualLiteral)));
            Assert.IsTrue(actExcel.ReturnValues.All(rv => rv.SimulatedActual == null));
        }

        [TestMethod]
        public void ReadCSVBraceContainingValuesStoredAsLiteralTest()
        {
            string bracePath = TestResources.GetTempFile("ActExcelBraceTemp.csv");
            File.WriteAllText(bracePath, "Name,Payload\r\nAlice,{CS Exp=1+1}\r\n");

            try
            {
                ActExcel actExcel = new ActExcel();
                actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), bracePath);
                actExcel.FileType = ActExcel.eFileType.CSV;
                actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
                actExcel.AddNewReturnParams = true;

                actExcel.Execute();

                Assert.IsTrue(string.IsNullOrEmpty(actExcel.Error), actExcel.Error);
                ActReturnValue payload = actExcel.ReturnValues.First(rv => rv.Param == "Payload");
                Assert.AreEqual("{CS Exp=1+1}", payload.Actual);
                Assert.IsNull(payload.SimulatedActual);
                Assert.AreEqual("{CS Exp=1+1}", payload.SimulatedActualLiteral);
                Assert.IsFalse(payload.IsTempItem);
            }
            finally
            {
                if (File.Exists(bracePath))
                {
                    File.Delete(bracePath);
                }
            }
        }

        [TestMethod]
        public void ReadCSVSelectAllRowsRemovesStalePathlessOutputsTest()
        {
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), csvPathTemp);
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Status='Ready'");
            actExcel.FileType = ActExcel.eFileType.CSV;
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.SelectAllRows = true;
            actExcel.ReturnValues.Add(new ActReturnValue
            {
                Active = true,
                Param = "Status",
                ParamCalculated = "Status",
                Expected = "Ready"
            });

            actExcel.Execute();

            Assert.IsTrue(string.IsNullOrEmpty(actExcel.Error), actExcel.Error);
            Assert.AreEqual(6, actExcel.ReturnValues.Count);
            Assert.IsTrue(actExcel.ReturnValues.All(rv => !string.IsNullOrEmpty(rv.Path) && !string.IsNullOrEmpty(rv.Actual)));
        }

        [TestMethod]
        public void ReadCSVSelectAllRowsPreservesConfiguredOutOfRangeRowTest()
        {
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), csvPathTemp);
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.SelectRowsWhere), "Status='Ready'");
            actExcel.FileType = ActExcel.eFileType.CSV;
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.SelectAllRows = true;
            actExcel.ReturnValues.Add(new ActReturnValue
            {
                Active = true,
                Param = "Status",
                ParamCalculated = "Status",
                Path = "5",
                PathCalculated = "5",
                Expected = "Ready",
                SimulatedActual = "OldValue"
            });

            actExcel.Execute();

            Assert.IsTrue(string.IsNullOrEmpty(actExcel.Error), actExcel.Error);
            ActReturnValue configuredRow = actExcel.ReturnValues.First(rv => rv.PathCalculated == "5");
            Assert.AreEqual("Ready", configuredRow.Expected);
            Assert.IsTrue(string.IsNullOrEmpty(configuredRow.Actual));
            Assert.IsNull(configuredRow.SimulatedActual);
        }

        [TestMethod]
        public void ReadCSVAllRowsWithCellAddressAndCollisionFreeNamesTest()
        {
            string collisionCsvPath = TestResources.GetTempFile("ActExcelCollisionTemp.csv");
            File.WriteAllText(
                collisionCsvPath,
                "__GingerCsvSourceRowNumber,Name_CellAddress,Name\r\nx,keep1,Alice\r\ny,keep2,Bob\r\n");

            try
            {
                ActExcel actExcel = new ActExcel();
                actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), collisionCsvPath);
                actExcel.FileType = ActExcel.eFileType.CSV;
                actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
                actExcel.SelectAllRows = true;
                actExcel.PullCellAddress = true;
                actExcel.AddNewReturnParams = true;

                actExcel.Execute();

                Assert.IsTrue(string.IsNullOrEmpty(actExcel.Error), actExcel.Error);
                Assert.AreEqual("x,y", string.Join(',', actExcel.ReturnValues.Where(rv => rv.Param == "__GingerCsvSourceRowNumber" && rv.Actual != null).Select(rv => rv.Actual)));
                Assert.AreEqual("keep1,keep2", string.Join(',', actExcel.ReturnValues.Where(rv => rv.Param == "Name_CellAddress" && rv.Actual != null).Select(rv => rv.Actual)));
                Assert.AreEqual("C2,C3", string.Join(',', actExcel.ReturnValues.Where(rv => rv.Param == "Name_CellAddress_2" && rv.Actual != null).Select(rv => rv.Actual)));
            }
            finally
            {
                if (File.Exists(collisionCsvPath))
                {
                    File.Delete(collisionCsvPath);
                }
            }
        }

        [TestMethod]
        public void ReadCSVPreservesConfiguredCellAddressReturnValueTest()
        {
            ActExcel actExcel = new ActExcel();
            actExcel.AddOrUpdateInputParamValueAndCalculatedValue(nameof(ActExcel.ExcelFileName), csvPathTemp);
            actExcel.FileType = ActExcel.eFileType.CSV;
            actExcel.ExcelActionType = ActExcel.eExcelActionType.ReadData;
            actExcel.PullCellAddress = true;
            actExcel.ReturnValues.Add(new ActReturnValue
            {
                Active = true,
                Param = "Description_CellAddress",
                ParamCalculated = "Description_CellAddress",
                StoreToValue = "MyAddressVar"
            });

            actExcel.Execute();

            Assert.IsTrue(string.IsNullOrEmpty(actExcel.Error), actExcel.Error);
            ActReturnValue addressReturnValue = actExcel.ReturnValues.First(rv => rv.Param == "Description_CellAddress");
            Assert.AreEqual("MyAddressVar", addressReturnValue.StoreToValue);
            Assert.AreEqual("C2", addressReturnValue.Actual);
        }

        [TestMethod]
        public void CSVOperationsEdgeCasesTest()
        {
            ICSVOperations csvOperations = new CSVOperations();

            // 1. Preserve excess fields on unmatched rows when writing
            string excessCsvPath = TestResources.GetTempFile("ActExcelExcessTemp.csv");
            File.WriteAllText(excessCsvPath, "A,B\r\n1,2\r\n3,4,keep\r\n");

            // 2. Clearing a one-column value preserves its row
            string oneColCsvPath = TestResources.GetTempFile("ActExcelOneColTemp.csv");
            File.WriteAllText(oneColCsvPath, "Value\r\nx");

            // 3. Leading blank row preserved for headerRowNumber="2"
            string leadingBlankCsvPath = TestResources.GetTempFile("ActExcelLeadingBlankTemp.csv");
            File.WriteAllText(leadingBlankCsvPath, "\r\nA,B\r\n1,2\r\n");

            // 4. Quoted empty record at EOF retained
            string quotedEmptyCsvPath = TestResources.GetTempFile("ActExcelQuotedEmptyTemp.csv");
            File.WriteAllText(quotedEmptyCsvPath, "Value\r\n\"\"");

            try
            {
                Assert.IsTrue(csvOperations.CSVWriteData(excessCsvPath, "A='1'", [System.Tuple.Create<string, object>("B", "20")], "1", ",", false));
                Assert.IsTrue(File.ReadAllText(excessCsvPath).Contains("3,4,keep"));

                Assert.IsTrue(csvOperations.CSVWriteData(oneColCsvPath, "Value='x'", [System.Tuple.Create<string, object>("Value", "")], "1", ",", false));
                DataTable clearedTable = csvOperations.CSVReadData(oneColCsvPath, null, true, "1", ",");
                Assert.AreEqual(1, clearedTable.Rows.Count);
                Assert.AreEqual("", clearedTable.Rows[0]["Value"]);

                DataTable leadingBlankTable = csvOperations.CSVReadData(leadingBlankCsvPath, null, true, "2", ",");
                Assert.AreEqual(1, leadingBlankTable.Rows.Count);
                Assert.AreEqual("1", leadingBlankTable.Rows[0]["A"]);
                Assert.AreEqual("2", leadingBlankTable.Rows[0]["B"]);

                DataTable quotedEmptyTable = csvOperations.CSVReadData(quotedEmptyCsvPath, null, true, "1", ",");
                Assert.AreEqual(1, quotedEmptyTable.Rows.Count);
                Assert.AreEqual("", quotedEmptyTable.Rows[0]["Value"]);
            }
            finally
            {
                foreach (string path in new[] { excessCsvPath, oneColCsvPath, leadingBlankCsvPath, quotedEmptyCsvPath })
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                }
            }
        }
    }
}