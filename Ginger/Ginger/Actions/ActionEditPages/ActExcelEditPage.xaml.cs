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
using Amdocs.Ginger.Common;
using Amdocs.Ginger.Common.InterfacesLib;
using Amdocs.Ginger.CoreNET.ActionsLib;
using GingerCore.Actions;
using Org.BouncyCastle.Ocsp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace Ginger.Actions
{
    /// <summary>
    /// Interaction logic for XLSReadDataToVariablesPage.xaml
    /// </summary>
    public partial class ActExcelEditPage
    {
        public ActionEditPage actp;
        private ActExcel mAct;
        private IExcelOperations mExcelOperations = new ExcelNPOIOperations();
        private const int VIEW_DATA_ROW_LIMIT = 50;
        private List<string>? SheetsList;
        private RadioButton mExcelRadioButton;
        private RadioButton mCSVRadioButton;
        private Label mActionLabel;
        private Label mFilePathLabel;
        private Label mDataLabel;
        private StackPanel mSheetNamePanel;
        private StackPanel mDelimiterPanel;
        private StackPanel mPrimaryKeyColumnPanel;
        private ComboBox mDelimiterComboBox;
        private TextBlock mCSVWherePlaceholderTextBlock;
        private TextBlock mFileExtensionErrorTextBlock;
        public ActExcelEditPage(ActExcel act)
        {
            
            InitializeComponent();
            mExcelRadioButton = (RadioButton)FindName("rdExcel");
            mCSVRadioButton = (RadioButton)FindName("rdCSV");
            mActionLabel = (Label)FindName("ActionLabel");
            mFilePathLabel = (Label)FindName("FilePathLabel");
            mDataLabel = (Label)FindName("DataLabel");
            mSheetNamePanel = (StackPanel)FindName("SheetNamePanel");
            mDelimiterPanel = (StackPanel)FindName("DelimiterPanel");
            mPrimaryKeyColumnPanel = (StackPanel)FindName("xPrimaryKeyColSP");
            mDelimiterComboBox = (ComboBox)FindName("DelimiterComboBox");
            mCSVWherePlaceholderTextBlock = (TextBlock)FindName("CSVWherePlaceholderTextBlock");
            mFileExtensionErrorTextBlock = FileExtensionErrorTextBlock;
            mAct = act;
            this.DataContext = mAct;
            ExcelFileNameTextBox.ValueTextBox.AddHandler(
                TextBox.TextChangedEvent,
                new TextChangedEventHandler(FileNameTextBox_TextChanged),
                true);
            ExcelFileNameTextBox.ValueTextBox.LostFocus += FileNameTextBox_LostFocus;
            SelectRowsWhereTextBox.ValueTextBox.TextChanged += SelectRowsWhereTextBox_TextChanged;
            Bind();
            mAct.SolutionFolder = WorkSpace.Instance.Solution.Folder.ToUpper();
        }

        public void Bind()
        {
            //GingerCore.GeneralLib.BindingHandler.ObjFieldBinding(rdByAddress, RadioButton.IsCheckedProperty, mAct, nameof(ActExcel.eDataSelectionMethod));

            BindActionComboBox();
            ExcelFileNameTextBox.BindControl(Context.GetAsContext(mAct.Context), mAct, nameof(ActExcel.ExcelFileName));
            SheetNamComboBox.BindControl(mAct, nameof(ActExcel.SheetName));
            SelectRowsWhereTextBox.BindControl(Context.GetAsContext(mAct.Context), mAct, nameof(ActExcel.SelectRowsWhere));
            GingerCore.GeneralLib.BindingHandler.ObjFieldBinding(SelectAllRows, CheckBox.IsCheckedProperty, mAct, nameof(ActExcel.SelectAllRows));
            PrimaryKeyColumnTextBox.BindControl(Context.GetAsContext(mAct.Context), mAct, nameof(ActExcel.PrimaryKeyColumn));
            HeaderRowNumTextBox.BindControl(Context.GetAsContext(mAct.Context), mAct, nameof(ActExcel.HeaderRowNum));

            SetDataUsedTextBox.BindControl(Context.GetAsContext(mAct.Context), mAct, nameof(ActExcel.SetDataUsed));
            ColMappingRulesTextBox.BindControl(Context.GetAsContext(mAct.Context), mAct, nameof(ActExcel.ColMappingRules));

            GingerCore.GeneralLib.BindingHandler.ObjFieldBinding(xPullCellAddressCheckBox, CheckBox.IsCheckedProperty, mAct, nameof(ActExcel.PullCellAddress));
            CellAddressTextBox.BindControl(Context.GetAsContext(mAct.Context), mAct, nameof(ActExcel.SelectCellAddress));

            mExcelRadioButton.IsChecked = mAct.FileType == ActExcel.eFileType.Excel;
            mCSVRadioButton.IsChecked = mAct.FileType == ActExcel.eFileType.CSV;
            SelectDelimiter();

            RemoveExcelOnlyCsvInputs();
            UpdateVisibility();
            ValidateFileExtension();
            EnableSheetNameComboBox();
            if (mAct.FileType == ActExcel.eFileType.CSV)
            {
                _ = EnsureCSVReturnValuesFromFile();
            }
            if (mAct.FileType == ActExcel.eFileType.Excel && !string.IsNullOrEmpty(mAct.ExcelFileName))
            {
                FillSheetCombo();
            }
        }


        private void UpdateVisibility()
        {
            bool isCSV = mAct.FileType == ActExcel.eFileType.CSV;
            mActionLabel.Content = isCSV ? "CSV Action:" : "Excel Action:";
            mFilePathLabel.Content = isCSV ? "CSV File Path:" : "Excel File Path:";
            mDataLabel.Content = isCSV ? "CSV Data:" : "Excel Data:";
            mSheetNamePanel.Visibility = isCSV ? Visibility.Collapsed : Visibility.Visible;
            mDelimiterPanel.Visibility = isCSV ? Visibility.Visible : Visibility.Collapsed;
            mPrimaryKeyColumnPanel.Visibility = isCSV ? Visibility.Collapsed : Visibility.Visible;
            SelectRowsWhereTextBox.ToolTip = isCSV
                ? "CSV filter example: columnName='value1' AND (ColumnName='value2' OR ColumnName='value3')"
                : "[Column Name]=Value OR Cell Address (e.g. A2)";
            UpdateCSVWherePlaceholder();
            xOpenExcelButton.Content = isCSV ? "Open File" : "Open Excel";

            // 1. Radio Buttons Visibility (Only for ReadCellData & WriteData)
            bool showRadios = mAct.ExcelActionType is ActExcel.eExcelActionType.ReadData or ActExcel.eExcelActionType.ReadCellData or ActExcel.eExcelActionType.WriteData; xRadioDataSelectionPanel.Visibility = showRadios ? Visibility.Visible : Visibility.Collapsed;

            // 2. Determine if "By Address" is active
            // Safety check: rdByAddress might be null during init, so we check visibility too
            bool isByAddress = (mAct.GetInputParamValue(nameof(mAct.DataSelectionMethod)) == "ByCellAddress" ? true : false);
            if (isCSV)
            {
                isByAddress = false;
                xRadioDataSelectionPanel.Visibility = Visibility.Collapsed;
            }
            rdByAddress.IsChecked = isByAddress;
            rdByParams.IsChecked = !isByAddress;
            // 3. Main Input Panels Logic
            if (mAct.ExcelActionType == ActExcel.eExcelActionType.GetSheetDetails)
            {
                // Hide inputs for GetSheetDetails
                pnlDatabaseOptions.Visibility = Visibility.Collapsed;
                xAddressInputPanel.Visibility = Visibility.Collapsed;
            }
            else if (isByAddress)
            {
                // ADDRESS MODE: Show Address Box, Hide Database params
                pnlDatabaseOptions.Visibility = Visibility.Collapsed;
                xAddressInputPanel.Visibility = Visibility.Visible;
            }
            else
            {
                // PARAM MODE: Show Database params, Hide Address Box
                pnlDatabaseOptions.Visibility = Visibility.Visible;
                xAddressInputPanel.Visibility = Visibility.Collapsed;
            }

            // 4. "Pull Cell Address" Checkbox (Only ReadData)
            if ((mAct.ExcelActionType == ActExcel.eExcelActionType.ReadData || mAct.ExcelActionType == ActExcel.eExcelActionType.ReadCellData) &&  rdByParams.IsChecked == true)
            {
                xPullCellAddressCheckBox.Visibility = Visibility.Visible;
            }
            else
            {
                xPullCellAddressCheckBox.Visibility = Visibility.Collapsed;
            }

            // 5. Write Value Field (SetDataUsed)
            // Show for WriteData (Always)
            // Show for ReadData
            // HIDE for ReadCellData 
            if (mAct.ExcelActionType == ActExcel.eExcelActionType.WriteData )
            {
                ColMappingRulesSection.Visibility = Visibility.Visible;
            }
            else
            {
                ColMappingRulesSection.Visibility = Visibility.Collapsed;
            }

            // 6. Bulk Write Field (ColMappingRules)
            // Show ONLY for WriteData in PARAMETER mode.
            if (mAct.ExcelActionType == ActExcel.eExcelActionType.WriteData && isByAddress)
            {
                ColMappingRulesSection.Visibility = Visibility.Visible;
                SetDataUsedSection.Visibility = Visibility.Collapsed;

            }
            else if (mAct.ExcelActionType == ActExcel.eExcelActionType.WriteData && !isByAddress)
            {
                ColMappingRulesSection.Visibility = Visibility.Visible;
                SetDataUsedSection.Visibility = Visibility.Visible;
            }
            else
            {
                ColMappingRulesSection.Visibility = Visibility.Collapsed;
                SetDataUsedSection.Visibility = Visibility.Collapsed;
            }

            if (isCSV)
            {
                SetDataUsedSection.Visibility = Visibility.Collapsed;
            }
        }

        private void ExcelActionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ContextProcessInputValueForDriver();
            //mAct.SelectCellAddress = string.Empty;
            UpdateVisibility();

            if (mAct.ExcelActionType != ActExcel.eExcelActionType.WriteData)
            {
                mAct.ColMappingRules = string.Empty;
            }
        }

        private void BrowseExcelButton_Click(object sender, RoutedEventArgs e)
        {
            if (General.SetupBrowseFile(new System.Windows.Forms.OpenFileDialog()
            {
                DefaultExt = mAct.FileType == ActExcel.eFileType.CSV ? "*.csv" : "*.xlsx or .xls or .xlsm",
                Filter = mAct.FileType == ActExcel.eFileType.CSV
                    ? "CSV Files (*.csv)|*.csv"
                    : "Excel Files (*.xlsx, *.xls, *.xlsm)|*.xlsx;*.xls;*.xlsm"
            }) is string fileName)
            {
                ExcelFileNameTextBox.ValueTextBox.Text = fileName;
                SheetsList = null;
                GingerCore.General.FillComboFromList(SheetNamComboBox, SheetsList);
                mAct.SheetName = "";
                if (mAct.FileType == ActExcel.eFileType.Excel)
                {
                    FillSheetCombo();
                }
                else
                {
                    _ = EnsureCSVReturnValuesFromFile();
                }
            }
        }

        private async Task FillSheetCombo()
        {
            if (mAct.FileType == ActExcel.eFileType.CSV)
            {
                return;
            }

            ContextProcessInputValueForDriver();
            if (SheetsList == null || !SheetsList.Any())
            {
                DisableSheetNameComboBox();
                MakeLoaderVisible();
                mExcelOperations.Dispose();
                await Task.Run(() =>
                {
                    try
                    {
                        SheetsList = mExcelOperations.GetSheets(mAct.CalculatedFileName);
                        Dispatcher.Invoke(() =>
                        {
                            GingerCore.General.FillComboFromList(SheetNamComboBox, SheetsList);
                        });
                    }
                    catch (Exception) 
                    {
                        ShowErrorResponse(); 
                    }
                    finally 
                    { 
                        Dispatcher.Invoke(() => { EnableSheetNameComboBox(); HideLoader(); }); 
                    }
                });
            }
        }

        private void DisableSheetNameComboBox() { WeakEventManager<ComboBox, EventArgs>.RemoveHandler(source: SheetNamComboBox, eventName: nameof(ComboBox.DropDownOpened), handler: SheetNamComboBox_DropDownOpened); }
        private void EnableSheetNameComboBox() { WeakEventManager<ComboBox, EventArgs>.AddHandler(source: SheetNamComboBox, eventName: nameof(ComboBox.DropDownOpened), handler: SheetNamComboBox_DropDownOpened); }
        private void ContextProcessInputValueForDriver()
        {
            var context = Context.GetAsContext(mAct.Context);
            if (context != null)
            {
                context.Runner.ProcessInputValueForDriver(mAct);
            }
        }

        private async void ViewDataButton_Click(object sender, RoutedEventArgs e)
        {
            xViewDataLoader.Visibility = Visibility.Visible;
            ExcelDataGrid.Visibility = Visibility.Collapsed;
            await Task.Run(() =>
            {
                try
                {
                    ContextProcessInputValueForDriver();
                    DataTable excelSheetData = GetExcelSheetData(true);
                    if (excelSheetData == null)
                    {
                        return;
                    }
                    Dispatcher.Invoke(() => { ExcelDataGrid.Visibility = Visibility.Visible; SetExcelDataGridItemsSource(excelSheetData); });
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() => { Reporter.ToUser(eUserMsgKey.StaticErrorMessage, ex.Message); });
                }
                finally 
                { 
                    Dispatcher.Invoke(() => xViewDataLoader.Visibility = Visibility.Collapsed); 
                }
            });
        }

        private void SetExcelDataGridItemsSource(DataTable excelSheetData)
        {
            CreateExcelDataGridColumns(excelSheetData);
            ObservableCollection<object?[]> excelDataGridRows = [];
            BindingOperations.EnableCollectionSynchronization(excelDataGridRows, excelDataGridRows);
            ExcelDataGrid.ItemsSource = excelDataGridRows;
            CopyExcelSheetRowsToExcelDataGridRows(excelSheetData.Rows, excelDataGridRows);
        }

        private void CreateExcelDataGridColumns(DataTable excelSheetData)
        {
            ExcelDataGrid.Columns.Clear();
            for (int columnIndex = 0; columnIndex < excelSheetData.Columns.Count; columnIndex++)
            {
                DataColumn excelSheetColumn = excelSheetData.Columns[columnIndex];
                ExcelDataGrid.Columns.Add(new DataGridTextColumn() { Header = excelSheetColumn.ColumnName, Binding = new Binding($"[{columnIndex}]") });
            }
        }

        private void ShowErrorResponse() { Dispatcher.Invoke(() => { Reporter.ToUser(eUserMsgKey.ExcelInvalidFieldData); }); }
        private Task CopyExcelSheetRowsToExcelDataGridRows(DataRowCollection excelSheetRows, ObservableCollection<object?[]> excelDataGridRows)
        {
            return Task.Run(() => { foreach (DataRow excelSheetRow in excelSheetRows) { lock (excelDataGridRows) { excelDataGridRows.Add(excelSheetRow.ItemArray); } } });
        }
        private void MakeLoaderVisible() { xLoader.Visibility = Visibility.Visible; }
        private void HideLoader() { xLoader.Visibility = Visibility.Hidden; }

        private async void ViewWhereButton_Click(object sender, RoutedEventArgs e)
        {
            xViewDataLoader.Visibility = Visibility.Visible;
            ExcelDataGrid.Visibility = Visibility.Collapsed;
            await Task.Run(() =>
            {
                try
                {
                    ContextProcessInputValueForDriver();
                    bool isByAddressPresent = mAct.DataSelectionMethod == ActExcel.eDataSelectionMethod.ByCellAddress;
                    List<string> requiredFields = mAct.FileType == ActExcel.eFileType.CSV
                        ? [nameof(mAct.CalculatedFileName), nameof(mAct.SelectRowsWhere)]
                        : isByAddressPresent
                            ? [nameof(mAct.CalculatedFileName), nameof(mAct.CalculatedSheetName), nameof(mAct.SelectCellAddress)]
                            : [nameof(mAct.CalculatedFileName), nameof(mAct.CalculatedSheetName), nameof(mAct.SelectRowsWhere)];
                    if (!mAct.CheckMandatoryFieldsExists(requiredFields))
                        {
                            return;
                        }

                    DataTable excelSheetData = GetExcelSheetData(false);
                    if (excelSheetData == null)
                    {
                        return;
                    }
                    Dispatcher.Invoke(() => { ExcelDataGrid.Visibility = Visibility.Visible; SetExcelDataGridItemsSource(excelSheetData); });
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() => { Reporter.ToUser(eUserMsgKey.StaticErrorMessage, ex.Message); });
                }
                finally
                {
                    Dispatcher.Invoke(() => xViewDataLoader.Visibility = Visibility.Collapsed);
                }
            });
        }

        DataTable GetExcelSheetData(bool isViewAllData)
        {
            try
            {
                if (mAct.FileType == ActExcel.eFileType.CSV)
                {
                    using CSVOperations csvOperations = new();
                    DataTable csvData = csvOperations.CSVReadData(
                        mAct.CalculatedFileName,
                        isViewAllData ? null : mAct.CalculatedFilter,
                        isViewAllData || mAct.SelectAllRows,
                        mAct.CalculatedHeaderRowNum,
                        mAct.Delimiter);

                    mAct.EnsureCSVReturnValues(csvData);
                    if (csvData.Rows.Count > VIEW_DATA_ROW_LIMIT)
                    {
                        csvData = csvData.AsEnumerable().Take(VIEW_DATA_ROW_LIMIT).CopyToDataTable();
                    }

                    return csvData;
                }

                if (!mAct.CheckMandatoryFieldsExists([nameof(mAct.CalculatedFileName), nameof(mAct.CalculatedSheetName)])) return null;
                if (!isViewAllData && (mAct.ExcelActionType == ActExcel.eExcelActionType.ReadCellData || (mAct.ExcelActionType == ActExcel.eExcelActionType.ReadData)) && mAct.DataSelectionMethod == ActExcel.eDataSelectionMethod.ByCellAddress && !string.IsNullOrWhiteSpace(mAct.CalculatedFilter))
                {
                    return mExcelOperations.ReadCellData(mAct.CalculatedFileName, mAct.CalculatedSheetName, mAct.CalculatedFilter, mAct.SelectAllRows, mAct.CalculatedHeaderRowNum);
                }
                return mExcelOperations.ReadDataWithRowLimit(mAct.CalculatedFileName, mAct.CalculatedSheetName, isViewAllData ? null : mAct.CalculatedFilter, mAct.SelectAllRows, mAct.CalculatedHeaderRowNum, VIEW_DATA_ROW_LIMIT);
            }
            catch (Exception ex) { Reporter.ToLog(eLogLevel.ERROR, ex.Message, ex); throw; }
        }
        private void DataSelection_Changed(object sender, RoutedEventArgs e)
        {
           
            if (rdByAddress == null || rdByParams == null)
            {
                return;
            }

            if ((bool)rdByAddress.IsChecked)
            {
              
                mAct.DataSelectionMethod = ActExcel.eDataSelectionMethod.ByCellAddress;
                rdByParams.IsChecked = false;
                xPullCellAddressCheckBox.IsChecked = false;
                mAct.SelectRowsWhere = string.Empty;
                mAct.PrimaryKeyColumn = string.Empty;

            }
            else
            {
                mAct.DataSelectionMethod = ActExcel.eDataSelectionMethod.ByParameters;
                xPullCellAddressCheckBox.IsChecked = false;
                mAct.SelectCellAddress = string.Empty;
            }

            UpdateVisibility();
        }
        private void SheetNamComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            mAct.SheetName = SheetNamComboBox.Text;
            ContextProcessInputValueForDriver();
        }

        private void SheetNamComboBox_DropDownOpened(object sender, EventArgs e)
        {
            if (!mAct.CheckMandatoryFieldsExists([nameof(mAct.CalculatedFileName)]))
            {
                return;
            }
            FillSheetCombo();
        }

        private void SheetNamVEButton_Click(object sender, RoutedEventArgs e)
        {
            ValueExpressionEditorPage w = new ValueExpressionEditorPage(mAct, nameof(ActExcel.SheetName), Context.GetAsContext(mAct.Context));
            w.ShowAsWindow(eWindowShowStyle.Dialog);
            SheetNamComboBox.Text = mAct.SheetName;
        }

        private void FileType_Changed(object sender, RoutedEventArgs e)
        {
            if (mAct == null || mExcelRadioButton == null || mCSVRadioButton == null)
            {
                return;
            }

            mAct.FileType = mCSVRadioButton.IsChecked == true ? ActExcel.eFileType.CSV : ActExcel.eFileType.Excel;
            if (mAct.FileType == ActExcel.eFileType.CSV)
            {
                mAct.DataSelectionMethod = ActExcel.eDataSelectionMethod.ByParameters;
                RemoveExcelOnlyCsvInputs();
            }

            SheetsList = null;
            BindActionComboBox();
            UpdateVisibility();
            ValidateFileExtension();
            if (mAct.FileType == ActExcel.eFileType.CSV)
            {
                _ = EnsureCSVReturnValuesFromFile();
            }
        }

        private void RemoveExcelOnlyCsvInputs()
        {
            if (mAct.FileType != ActExcel.eFileType.CSV)
            {
                return;
            }

            mAct.RemoveInputParam(nameof(ActExcel.SheetName));
            mAct.RemoveInputParam(nameof(ActExcel.SetDataUsed));
            mAct.RemoveInputParam(nameof(ActExcel.PrimaryKeyColumn));
            mAct.RemoveInputParam(nameof(ActExcel.SelectCellAddress));
            mAct.RemoveInputParam(nameof(ActExcel.DataSelectionMethod));
        }

        private void FileNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ValidateFileExtension();
        }

        private void FileNameTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            ValidateFileExtension();
            if (mAct?.FileType == ActExcel.eFileType.CSV)
            {
                _ = EnsureCSVReturnValuesFromFile();
            }
        }

        private async Task EnsureCSVReturnValuesFromFile()
        {
            try
            {
                ContextProcessInputValueForDriver();
                string fileName = mAct.CalculatedFileName;
                if (!File.Exists(fileName))
                {
                    return;
                }

                DataTable csvData = await Task.Run(() =>
                {
                    using CSVOperations csvOperations = new();
                    return csvOperations.CSVReadData(
                        fileName,
                        null,
                        true,
                        mAct.CalculatedHeaderRowNum,
                        mAct.Delimiter);
                });

                mAct.EnsureCSVReturnValues(csvData);
            }
            catch (Exception ex)
            {
                Reporter.ToLog(eLogLevel.DEBUG, "Unable to load CSV output values.", ex);
            }
        }

        private void SelectRowsWhereTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateCSVWherePlaceholder();
        }

        private void UpdateCSVWherePlaceholder()
        {
            if (mCSVWherePlaceholderTextBlock == null || SelectRowsWhereTextBox?.ValueTextBox == null || mAct == null)
            {
                return;
            }

            bool showPlaceholder = mAct.FileType == ActExcel.eFileType.CSV
                && string.IsNullOrWhiteSpace(SelectRowsWhereTextBox.ValueTextBox.Text);
            mCSVWherePlaceholderTextBlock.Visibility = showPlaceholder
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private bool ValidateFileExtension()
        {
            if (mFileExtensionErrorTextBlock == null || mAct == null || ExcelFileNameTextBox?.ValueTextBox == null)
            {
                return true;
            }

            string fileName = ExcelFileNameTextBox.ValueTextBox.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(fileName))
            {
                mFileExtensionErrorTextBlock.Text = string.Empty;
                mFileExtensionErrorTextBlock.Visibility = Visibility.Collapsed;
                return true;
            }

            ActExcel.eFileType selectedFileType = mCSVRadioButton.IsChecked == true
                ? ActExcel.eFileType.CSV
                : ActExcel.eFileType.Excel;
            string extension = Path.GetExtension(fileName);
            bool valid = selectedFileType == ActExcel.eFileType.CSV
                ? string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase)
                : new[] { ".xls", ".xlsx", ".xlsm" }.Contains(extension, StringComparer.OrdinalIgnoreCase);

            if (!valid)
            {
                mFileExtensionErrorTextBlock.Text = selectedFileType == ActExcel.eFileType.CSV
                    ? "Please select a CSV file (.csv)."
                    : "Please select an Excel file (.xls, .xlsx, or .xlsm).";
                mFileExtensionErrorTextBlock.Visibility = Visibility.Visible;
            }
            else
            {
                mFileExtensionErrorTextBlock.Text = string.Empty;
                mFileExtensionErrorTextBlock.Visibility = Visibility.Collapsed;
            }

            return valid;
        }

        private void BindActionComboBox()
        {
            if (mAct.FileType == ActExcel.eFileType.CSV)
            {
                if (mAct.ExcelActionType is not ActExcel.eExcelActionType.ReadData and not ActExcel.eExcelActionType.WriteData)
                {
                    mAct.ExcelActionType = ActExcel.eExcelActionType.ReadData;
                }

                ExcelActionComboBox.BindControl(
                    mAct,
                    nameof(ActExcel.ExcelActionType),
                    new[] { ActExcel.eExcelActionType.ReadData, ActExcel.eExcelActionType.WriteData });
            }
            else
            {
                ExcelActionComboBox.BindControl(
                    mAct,
                    nameof(ActExcel.ExcelActionType),
                    Enum.GetValues<ActExcel.eExcelActionType>());
            }
        }

        private void SelectDelimiter()
        {
            string delimiter = string.IsNullOrEmpty(mAct.Delimiter) ? "," : mAct.Delimiter;
            mDelimiterComboBox.SelectedItem = mDelimiterComboBox.Items
                .OfType<ComboBoxItem>()
                .FirstOrDefault(item => (string)item.Tag == delimiter)
                ?? mDelimiterComboBox.Items[0];
        }

        private void DelimiterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (mDelimiterComboBox.SelectedItem is ComboBoxItem item && item.Tag is string delimiter)
            {
                mAct.Delimiter = delimiter;
            }
        }

        private void xOpenExcelButton_Click(object sender, RoutedEventArgs e)
        {
            if (!mAct.CheckMandatoryFieldsExists([nameof(mAct.CalculatedFileName)]))
            {
                return;
            }
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
            {
                FileName = mAct.CalculatedFileName,
                UseShellExecute = true
            });
        }

        private void HeaderNumValidation(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
        }
    }
}