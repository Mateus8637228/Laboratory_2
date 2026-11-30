using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using SortingApp.Algorithms;
using SortingApp.Models;
using SortingApp.Services;
using SortingApp.Visualization;

namespace SortingApp.Forms
{
  public class MainForm : Form
  {
    // ================== НАСТРОЙКИ ==================
    private const string DEFAULT_BOGO_LIMIT = "50000";
    private const string DEFAULT_GENERAL_LIMIT = "0";
    private const int ANIMATION_MAX_FRAMES = 500;
    private const int ANIMATION_BASE_DELAY = 205;
    private const int ANIMATION_STEP_DELAY = 20;
    private const int GRID_ROW_LIMIT = 1000;
    private const int BOGO_MAX_ELEMENTS = 100;

    // ================== Компоненты UI ==================
    private MenuStrip menuStrip;
    private TabControl tabControl;
    private DataGridView dataGridViewInput;
    private TabControl tabControlSorted;    // ← НОВОЕ: вкладки для каждого алгоритма
    private DataGridView dataGridViewResults;
    private Panel visualizationPanel;
    private Panel algorithmPanel;
    private CheckBox chkBubble, chkShaker, chkInsertion, chkQuick, chkBogo;
    private RadioButton rbAscending, rbDescending;
    private TextBox txtBogoLimit;
    private TextBox txtGeneralLimit;
    private TextBox txtManualInput;
    private CheckBox chkDetailedVisualization;
    private CheckBox chkIntegerOnly;
    private CheckBox chkAnimate;
    private TrackBar trkAnimationSpeed;
    private Label lblAnimationSpeed;
    private Label lblFastest;
    private StatusStrip statusStrip;
    private ToolStripStatusLabel statusLabel;
    private ProgressBar progressBar;

    // ================== Данные ==================
    private List<double> currentData = new List<double>();
    private List<ISortAlgorithm> algorithms;
    private SortVisualizer visualizer;

    // Защита от повторного запуска (Ctrl+R во время расчёта) и от
    // программной перезагрузки грида, которая не должна менять данные.
    private bool _isRunning;
    private bool _syncingGrid;

    // ================== Конструктор ==================
    public MainForm()
    {
      InitializeUI();
      InitializeAlgorithms();
      visualizer = new SortVisualizer(visualizationPanel);
    }

    private void InitializeAlgorithms()
    {
      algorithms = new List<ISortAlgorithm>
            {
                new BubbleSort(),
                new ShakerSort(),
                new InsertionSort(),
                new QuickSort(),
                new BogoSort()
            };
    }

    // ================== Построение интерфейса ==================
    private void InitializeUI()
    {
      Text = "Сортировка данных — WinForms";
      Width = 1360;
      Height = 820;
      StartPosition = FormStartPosition.CenterScreen;
      MinimumSize = new Size(1100, 650);
      Font = new Font("Segoe UI", 9);

      // ---------- MenuStrip ----------
      menuStrip = new MenuStrip();

      var fileMenu = new ToolStripMenuItem("Файл");
      fileMenu.DropDownItems.Add("Загрузить из Excel...", null, LoadFromExcel);
      fileMenu.DropDownItems.Add("Загрузить из Google Table...", null, LoadFromGoogle);
      fileMenu.DropDownItems.Add(new ToolStripSeparator());
      fileMenu.DropDownItems.Add("Сохранить результаты...", null, SaveResults);
      fileMenu.DropDownItems.Add(new ToolStripSeparator());
      fileMenu.DropDownItems.Add("Выход", null, (s, e) => Close());

      var actionMenu = new ToolStripMenuItem("Действия");
      actionMenu.DropDownItems.Add("Сгенерировать данные...", null, GenerateData);
      actionMenu.DropDownItems.Add("Рассчитать", null, RunSorting);
      actionMenu.DropDownItems.Add("Очистить", null, ClearAll);
      actionMenu.DropDownItems.Add(new ToolStripSeparator());
      actionMenu.DropDownItems.Add("Краш-тест (51234)", null, RunStressTest);

      var settingsMenu = new ToolStripMenuItem("Настройки");
      settingsMenu.DropDownItems.Add("Сбросить лимиты", null, (s, e) =>
      {
        txtBogoLimit.Text = DEFAULT_BOGO_LIMIT;
        txtGeneralLimit.Text = DEFAULT_GENERAL_LIMIT;
      });

      var helpMenu = new ToolStripMenuItem("Справка");
      helpMenu.DropDownItems.Add("О программе", null, (s, e) =>
          MessageBox.Show(
              "Приложение сортировки данных\nWinForms, C#\n5 алгоритмов",
              "О программе",
              MessageBoxButtons.OK,
              MessageBoxIcon.Information));

      menuStrip.Items.Add(fileMenu);
      menuStrip.Items.Add(actionMenu);
      menuStrip.Items.Add(settingsMenu);
      menuStrip.Items.Add(helpMenu);
      MainMenuStrip = menuStrip;
      Controls.Add(menuStrip);

      // ================== Верхний TabControl (ввод данных) ==================
      tabControl = new TabControl
      {
        Left = 10,
        Top = 30,
        Width = 410,
        Height = 400,
        Anchor = AnchorStyles.Top | AnchorStyles.Left
      };

      // Вкладка «Входные данные»
      var tabInput = new TabPage("Входные данные");

      // Панель ручного ввода: строка чисел + кнопка загрузки в таблицу.
      var manualPanel = new Panel
      {
        Dock = DockStyle.Top,
        Height = 58,
        Padding = new Padding(5, 3, 5, 3)
      };

      var lblManual = new Label
      {
        Text = "Ручной ввод (числа через запятую/пробел):",
        Left = 5,
        Top = 3,
        Width = 380,
        Height = 16
      };

      txtManualInput = new TextBox
      {
        Left = 5,
        Top = 21,
        Width = 250,
        Height = 23
      };
      txtManualInput.KeyPress += ManualInput_KeyPress;
      txtManualInput.KeyDown += (s, e) =>
      {
        if (e.KeyCode == Keys.Enter)
        {
          LoadManualInput(s, e);
          e.SuppressKeyPress = true;
        }
      };

      var btnManual = new Button
      {
        Text = "Загрузить",
        Left = 265,
        Top = 20,
        Width = 100,
        Height = 25
      };
      btnManual.Click += LoadManualInput;

      manualPanel.Controls.Add(lblManual);
      manualPanel.Controls.Add(txtManualInput);
      manualPanel.Controls.Add(btnManual);

      dataGridViewInput = new DataGridView
      {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = true,
        AllowUserToDeleteRows = true,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
      };
      dataGridViewInput.Columns.Add("Value", "Значение");
      dataGridViewInput.CellValidating += DataGridViewInput_CellValidating;
      dataGridViewInput.EditingControlShowing += DataGridViewInput_EditingControlShowing;
      dataGridViewInput.CellValueChanged += DataGridViewInput_CellValueChanged;
      dataGridViewInput.RowsRemoved += DataGridViewInput_RowsRemoved;

      // Сначала grid (Fill), затем панель (Top) — иначе панель перекроет таблицу.
      tabInput.Controls.Add(dataGridViewInput);
      tabInput.Controls.Add(manualPanel);
      tabControl.TabPages.Add(tabInput);

      // Вкладка «Отсортированные массивы» — внутри неё будет свой TabControl
      var tabSorted = new TabPage("Отсортированные массивы");
      tabControlSorted = new TabControl
      {
        Dock = DockStyle.Fill
      };
      tabSorted.Controls.Add(tabControlSorted);
      tabControl.TabPages.Add(tabSorted);

      Controls.Add(tabControl);

      // ---------- Панель алгоритмов ----------
      algorithmPanel = new Panel
      {
        Left = 440,
        Top = 30,
        Width = 260,
        Height = 400,
        BorderStyle = BorderStyle.FixedSingle,
        Anchor = AnchorStyles.Top | AnchorStyles.Left,
        AutoScroll = true
      };

      int y = 10;

      var lblAlg = new Label
      {
        Text = "Алгоритмы:",
        Left = 10,
        Top = y,
        Width = 200,
        Font = new Font("Segoe UI", 10, FontStyle.Bold)
      };
      algorithmPanel.Controls.Add(lblAlg);
      y += 30;

      chkBubble = CreateAlgorithmCheckBox("Пузырьковая", ref y);
      chkShaker = CreateAlgorithmCheckBox("Шейкерная", ref y);
      chkInsertion = CreateAlgorithmCheckBox("Вставками", ref y);
      chkQuick = CreateAlgorithmCheckBox("Быстрая", ref y);
      chkBogo = CreateAlgorithmCheckBox("BOGO", ref y);

      chkBubble.Checked = true;
      chkQuick.Checked = true;

      y += 5;
      var lblDir = new Label
      {
        Text = "Направление:",
        Left = 10,
        Top = y,
        Width = 200,
        Font = new Font("Segoe UI", 9, FontStyle.Bold)
      };
      algorithmPanel.Controls.Add(lblDir);
      y += 22;

      rbAscending = new RadioButton
      {
        Text = "По возрастанию",
        Left = 10,
        Top = y,
        Width = 200,
        Checked = true
      };
      algorithmPanel.Controls.Add(rbAscending);
      y += 22;

      rbDescending = new RadioButton
      {
        Text = "По убыванию",
        Left = 10,
        Top = y,
        Width = 200
      };
      algorithmPanel.Controls.Add(rbDescending);
      y += 25;

      var lblBogo = new Label
      {
        Text = "Лимит итераций BOGO:",
        Left = 10,
        Top = y,
        Width = 200
      };
      algorithmPanel.Controls.Add(lblBogo);
      y += 22;

      txtBogoLimit = new TextBox
      {
        Left = 10,
        Top = y,
        Width = 220,
        Text = DEFAULT_BOGO_LIMIT
      };
      txtBogoLimit.KeyPress += IntegerTextBox_KeyPress;
      txtBogoLimit.Validating += BogoLimit_Validating;
      algorithmPanel.Controls.Add(txtBogoLimit);
      y += 28;

      var lblGeneral = new Label
      {
        Text = "Общий лимит (0 = без лимита):",
        Left = 10,
        Top = y,
        Width = 220
      };
      algorithmPanel.Controls.Add(lblGeneral);
      y += 22;

      txtGeneralLimit = new TextBox
      {
        Left = 10,
        Top = y,
        Width = 220,
        Text = DEFAULT_GENERAL_LIMIT
      };
      txtGeneralLimit.KeyPress += IntegerTextBox_KeyPress;
      txtGeneralLimit.Validating += GeneralLimit_Validating;
      algorithmPanel.Controls.Add(txtGeneralLimit);
      y += 28;

      chkIntegerOnly = new CheckBox
      {
        Text = "Только целые числа",
        Left = 10,
        Top = y,
        Width = 220,
        Checked = false
      };
      chkIntegerOnly.CheckedChanged += (s, e) =>
      {
        if (!chkIntegerOnly.Checked || currentData.Count == 0) return;

        currentData = currentData.Select(v => Math.Round(v)).ToList();
        LoadDataToGrid(currentData);
      };
      algorithmPanel.Controls.Add(chkIntegerOnly);
      y += 25;

      chkDetailedVisualization = new CheckBox
      {
        Text = "Детальная визуализация",
        Left = 10,
        Top = y,
        Width = 220,
        Checked = true
      };
      algorithmPanel.Controls.Add(chkDetailedVisualization);
      y += 25;

      chkAnimate = new CheckBox
      {
        Text = "Анимировать сортировку",
        Left = 10,
        Top = y,
        Width = 220,
        Checked = false
      };
      chkAnimate.CheckedChanged += (s, e) =>
      {
        trkAnimationSpeed.Enabled = chkAnimate.Checked;
        lblAnimationSpeed.Enabled = chkAnimate.Checked;
      };
      algorithmPanel.Controls.Add(chkAnimate);
      y += 25;

      lblAnimationSpeed = new Label
      {
        Text = "Скорость: 8",
        Left = 10,
        Top = y,
        Width = 220,
        Enabled = false
      };
      algorithmPanel.Controls.Add(lblAnimationSpeed);
      y += 20;

      trkAnimationSpeed = new TrackBar
      {
        Left = 10,
        Top = y,
        Width = 220,
        Minimum = 1,
        Maximum = 10,
        Value = 8,
        TickFrequency = 1,
        Enabled = false
      };
      trkAnimationSpeed.ValueChanged += (s, e) =>
      {
        lblAnimationSpeed.Text = $"Скорость: {trkAnimationSpeed.Value}";
      };
      algorithmPanel.Controls.Add(trkAnimationSpeed);

      // Процесс сортировки виден сразу, без дополнительного включения галочки.
      chkAnimate.Checked = true;

      Controls.Add(algorithmPanel);

      // ---------- Панель визуализации ----------
      visualizationPanel = new Panel
      {
        Left = 710,
        Top = 30,
        Width = 620,
        Height = 400,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = Color.White,
        Anchor = AnchorStyles.Top | AnchorStyles.Right,
        AutoScroll = false
      };
      Controls.Add(visualizationPanel);

      // ---------- Результаты ----------
      var lblResults = new Label
      {
        Text = "Результаты сортировки:",
        Left = 10,
        Top = 440,
        Width = 300,
        Font = new Font("Segoe UI", 10, FontStyle.Bold)
      };
      Controls.Add(lblResults);

      dataGridViewResults = new DataGridView
      {
        Left = 10,
        Top = 465,
        Width = 1000,
        Height = 250,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
      };
      dataGridViewResults.Columns.Add("Algorithm", "Алгоритм");
      dataGridViewResults.Columns.Add("Time", "Время (мс)");
      dataGridViewResults.Columns.Add("Iterations", "Итераций");
      dataGridViewResults.Columns.Add("Count", "Элементов");
      dataGridViewResults.Columns.Add("Status", "Статус");
      Controls.Add(dataGridViewResults);

      lblFastest = new Label
      {
        Text = "⚡ Самый быстрый: —",
        Left = 1020,
        Top = 465,
        Width = 320,
        Height = 40,
        Font = new Font("Segoe UI", 11, FontStyle.Bold),
        ForeColor = Color.DarkGreen,
        Anchor = AnchorStyles.Top | AnchorStyles.Right
      };
      Controls.Add(lblFastest);

      progressBar = new ProgressBar
      {
        Left = 1020,
        Top = 520,
        Width = 320,
        Height = 25,
        Anchor = AnchorStyles.Top | AnchorStyles.Right
      };
      Controls.Add(progressBar);

      statusStrip = new StatusStrip();
      statusLabel = new ToolStripStatusLabel("Готово");
      statusStrip.Items.Add(statusLabel);
      Controls.Add(statusStrip);
    }

    private CheckBox CreateAlgorithmCheckBox(string text, ref int y)
    {
      var cb = new CheckBox
      {
        Text = text,
        Left = 10,
        Top = y,
        Width = 220
      };
      algorithmPanel.Controls.Add(cb);
      y += 28;
      return cb;
    }

    // ================== Валидация ввода ==================
    private void DataGridViewInput_CellValidating(
        object sender, DataGridViewCellValidatingEventArgs e)
    {
      if (e.ColumnIndex != 0) return;
      if (e.FormattedValue == null) return;

      string value = e.FormattedValue.ToString().Trim();

      // Пустая ячейка допустима только у новой строки: она просто не добавляется.
      if (string.IsNullOrWhiteSpace(value))
      {
        if (!dataGridViewInput.Rows[e.RowIndex].IsNewRow)
        {
          e.Cancel = true;
          ShowInputError("Ячейка не может быть пустой. Введите число.");
        }
        return;
      }

      double parsed;
      if (!ValidationService.TryParseDouble(value, out parsed))
      {
        e.Cancel = true;
        ShowInputError($"Некорректное значение: '{value}'. Введите число.");
        return;
      }

      if (chkIntegerOnly != null && chkIntegerOnly.Checked &&
          !ValidationService.IsInteger(parsed))
      {
        e.Cancel = true;
        ShowInputError(
            $"В режиме «Только целые числа» нельзя вводить '{value}'.\n" +
            "Введите целое число или снимите галочку.");
      }
    }

    private void DataGridViewInput_EditingControlShowing(
        object sender, DataGridViewEditingControlShowingEventArgs e)
    {
      if (dataGridViewInput.CurrentCell == null ||
          dataGridViewInput.CurrentCell.ColumnIndex != 0)
        return;

      var textBox = e.Control as TextBox;
      if (textBox == null) return;

      // EditingControl переиспользуется: сначала снимаем старый обработчик.
      textBox.KeyPress -= NumericCell_KeyPress;
      textBox.KeyPress += NumericCell_KeyPress;
    }

    private void NumericCell_KeyPress(object sender, KeyPressEventArgs e)
    {
      if (_syncingGrid) return;

      var textBox = sender as TextBox;
      if (textBox == null) return;

      bool allowDecimal = chkIntegerOnly == null || !chkIntegerOnly.Checked;

      e.Handled = !ValidationService.IsAllowedNumericKey(
          e.KeyChar,
          textBox.Text,
          textBox.SelectionStart,
          textBox.SelectionLength,
          allowDecimal);
    }

    /// <summary>
    /// Ручной ввод: ячейка грида — это окно в currentData.
    /// Меняем соответствующий элемент, а не игнорируем ввод, как было раньше.
    /// </summary>
    private void DataGridViewInput_CellValueChanged(
        object sender, DataGridViewCellEventArgs e)
    {
      if (_syncingGrid || e.ColumnIndex != 0 || e.RowIndex < 0) return;

      var row = dataGridViewInput.Rows[e.RowIndex];
      if (row.IsNewRow) return;

      object cellValue = row.Cells[0].Value;
      string text = cellValue == null ? "" : cellValue.ToString().Trim();

      if (string.IsNullOrWhiteSpace(text))
      {
        if (e.RowIndex < currentData.Count)
          currentData.RemoveAt(e.RowIndex);
        return;
      }

      double value;
      if (!ValidationService.TryParseDouble(text, out value)) return;

      if (chkIntegerOnly != null && chkIntegerOnly.Checked)
        value = Math.Round(value);

      // В гриде показаны первые GRID_ROW_LIMIT элементов. Всё, что ниже,
      // считаем новыми элементами, а не заменой скрытой части массива.
      if (e.RowIndex >= GRID_ROW_LIMIT || e.RowIndex >= currentData.Count)
        currentData.Add(value);
      else
        currentData[e.RowIndex] = value;

      statusLabel.Text = $"Данных: {currentData.Count}";
    }

    private void DataGridViewInput_RowsRemoved(
        object sender, DataGridViewRowsRemovedEventArgs e)
    {
      if (_syncingGrid) return;

      for (int k = 0; k < e.RowCount; k++)
      {
        int index = e.RowIndex + k;
        if (index >= 0 && index < currentData.Count)
          currentData.RemoveAt(index);
      }

      statusLabel.Text = $"Данных: {currentData.Count}";
    }

    private void IntegerTextBox_KeyPress(object sender, KeyPressEventArgs e)
    {
      e.Handled = !ValidationService.IsAllowedIntegerKey(e.KeyChar);
    }

    private void BogoLimit_Validating(object sender, CancelEventArgs e)
    {
      int value;
      if (!ValidationService.TryParseInt(txtBogoLimit.Text, out value) || value <= 0)
      {
        e.Cancel = true;
        ShowInputError("Лимит BOGO должен быть целым числом больше 0.");
      }
    }

    private void GeneralLimit_Validating(object sender, CancelEventArgs e)
    {
      int value;
      if (!ValidationService.TryParseInt(txtGeneralLimit.Text, out value) || value < 0)
      {
        e.Cancel = true;
        ShowInputError("Общий лимит должен быть целым числом ≥ 0 (0 = без лимита).");
      }
    }

    private void ShowInputError(string message)
    {
      MessageBox.Show(message, "Ошибка ввода",
          MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    // ================== Ручной ввод строки чисел ==================
    private void ManualInput_KeyPress(object sender, KeyPressEventArgs e)
    {
      char c = e.KeyChar;

      // Никаких букв: только цифры, разделители и знак числа.
      bool allowed = char.IsControl(c) || char.IsDigit(c) ||
                     c == ' ' || c == '\t' || c == ',' || c == '.' ||
                     c == ';' || c == '-' || c == '+';

      e.Handled = !allowed;
    }

    private void LoadManualInput(object sender, EventArgs e)
    {
      string error;
      List<double> data = ParseManualInput(txtManualInput.Text, out error);

      if (error != null)
      {
        ShowInputError(error);
        return;
      }

      if (chkIntegerOnly.Checked)
        data = data.Select(v => Math.Round(v)).ToList();

      currentData = data;
      LoadDataToGrid(currentData);
      txtManualInput.Clear();
      statusLabel.Text = $"Введено вручную: {currentData.Count} элементов";
    }

    /// <summary>
    /// Разделители: пробел, запятая, точка с запятой, перенос строки.
    /// Одна запятая внутри токена — десятичный разделитель (1,5),
    /// несколько запятых — разделитель чисел (1,2,3).
    /// </summary>
    private static List<double> ParseManualInput(string input, out string error)
    {
      error = null;
      var result = new List<double>();

      if (string.IsNullOrWhiteSpace(input))
      {
        error = "Введите хотя бы одно число.";
        return result;
      }

      // Сначала делим по пробелам/точке с запятой. Затем внутри токена:
      // одна запятая = десятичный разделитель, несколько = разделитель чисел.
      string[] tokens = input.Split(
          new[] { ' ', '\t', '\r', '\n', ';' },
          StringSplitOptions.RemoveEmptyEntries);

      foreach (string token in tokens)
      {
        int commas = token.Count(c => c == ',');

        if (commas > 1)
        {
          foreach (string part in token.Split(new[] { ',' },
              StringSplitOptions.RemoveEmptyEntries))
          {
            double value;
            if (!ValidationService.TryParseDouble(part, out value))
            {
              error = $"Некорректное значение: '{part}'. Разрешены только числа.";
              return new List<double>();
            }
            result.Add(value);
          }
          continue;
        }

        string normalized = token.Replace(',', '.');
        double number;
        if (!ValidationService.TryParseDouble(normalized, out number))
        {
          error = $"Некорректное значение: '{token}'. Разрешены только числа.";
          return new List<double>();
        }

        result.Add(number);
      }

      if (result.Count == 0)
        error = "Введите хотя бы одно число.";

      return result;
    }

    // ================== Меню: генерация ==================
    private void GenerateData(object sender, EventArgs e)
    {
      using (var dlg = new GenerateDataDialog())
      {
        if (dlg.ShowDialog(this) == DialogResult.OK &&
            dlg.GeneratedData != null)
        {
          var data = dlg.GeneratedData;

          if (chkIntegerOnly != null && chkIntegerOnly.Checked)
            data = data.Select(v => Math.Round(v)).ToList();

          currentData = data;
          LoadDataToGrid(currentData);
          statusLabel.Text = $"Сгенерировано: {currentData.Count} элементов";
        }
      }
    }

    // ================== Меню: Excel ==================
    private void LoadFromExcel(object sender, EventArgs e)
    {
      using (var ofd = new OpenFileDialog())
      {
        ofd.Filter = "Excel Files|*.xlsx;*.xls";
        ofd.Title = "Выберите Excel-файл";

        if (ofd.ShowDialog(this) != DialogResult.OK) return;

        try
        {
          var data = ExcelLoader.Load(ofd.FileName);

          if (data.Count == 0)
          {
            MessageBox.Show("В файле не найдено числовых данных.",
                "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
          }

          if (chkIntegerOnly != null && chkIntegerOnly.Checked)
            data = data.Select(v => Math.Round(v)).ToList();

          currentData = data;
          LoadDataToGrid(currentData);
          statusLabel.Text = $"Загружено из Excel: {data.Count} элементов";
        }
        catch (Exception ex)
        {
          MessageBox.Show($"Ошибка загрузки Excel:\n{ex.Message}",
              "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
      }
    }

    // ================== Меню: Google ==================
    private async void LoadFromGoogle(object sender, EventArgs e)
    {
      using (var dlg = new GoogleTableDialog())
      {
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
          statusLabel.Text = "Загрузка из Google Table...";
          Cursor = Cursors.WaitCursor;

          var data = await GoogleTableLoader.LoadAsync(dlg.Url);

          if (data.Count == 0)
          {
            MessageBox.Show("В таблице не найдено числовых данных.",
                "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
            statusLabel.Text = "Готово";
            return;
          }

          if (chkIntegerOnly != null && chkIntegerOnly.Checked)
            data = data.Select(v => Math.Round(v)).ToList();

          currentData = data;
          LoadDataToGrid(currentData);
          statusLabel.Text = $"Загружено из Google: {data.Count} элементов";
        }
        catch (Exception ex)
        {
          MessageBox.Show($"Ошибка загрузки Google Table:\n{ex.Message}",
              "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
          statusLabel.Text = "Ошибка загрузки";
        }
        finally { Cursor = Cursors.Default; }
      }
    }

    // ================== Меню: сохранение ==================
    private void SaveResults(object sender, EventArgs e)
    {
      if (dataGridViewResults.Rows.Count == 0)
      {
        MessageBox.Show("Нет результатов для сохранения.",
            "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return;
      }

      using (var sfd = new SaveFileDialog())
      {
        sfd.Filter = "CSV|*.csv|Text|*.txt";
        sfd.FileName = "sort_results";

        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        try
        {
          using (var writer = new System.IO.StreamWriter(
              sfd.FileName, false, System.Text.Encoding.UTF8))
          {
            var headers = new List<string>();
            foreach (DataGridViewColumn col in dataGridViewResults.Columns)
              headers.Add(col.HeaderText);
            writer.WriteLine(string.Join(";", headers));

            foreach (DataGridViewRow row in dataGridViewResults.Rows)
            {
              if (row.IsNewRow) continue;
              var cells = new List<string>();
              foreach (DataGridViewCell cell in row.Cells)
                cells.Add(cell.Value?.ToString() ?? "");
              writer.WriteLine(string.Join(";", cells));
            }
          }

          statusLabel.Text = $"Сохранено: {sfd.FileName}";
        }
        catch (Exception ex)
        {
          MessageBox.Show($"Ошибка сохранения:\n{ex.Message}",
              "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
      }
    }

    // ================== Меню: очистка ==================
    private void ClearAll(object sender, EventArgs e)
    {
      var result = MessageBox.Show(
          "Очистить все данные и результаты?",
          "Подтверждение",
          MessageBoxButtons.YesNo,
          MessageBoxIcon.Question);

      if (result != DialogResult.Yes) return;

      currentData.Clear();

      _syncingGrid = true;
      try { dataGridViewInput.Rows.Clear(); }
      finally { _syncingGrid = false; }

      dataGridViewResults.Rows.Clear();
      visualizer.Clear();
      tabControlSorted.TabPages.Clear();
      lblFastest.Text = "⚡ Самый быстрый: —";
      progressBar.Value = 0;
      statusLabel.Text = "Очищено";
    }

    // ================== Меню: краш-тест ==================
    private void RunStressTest(object sender, EventArgs e)
    {
      currentData = DataGenerator.Generate(51234, -1e15, 1e15, true);
      LoadDataToGrid(currentData);
      chkDetailedVisualization.Checked = false;
      chkAnimate.Checked = false;

      statusLabel.Text = "Краш-тест: 51234 элемента...";
      RunSorting(sender, e);
    }

    // ============================================================
    //  ГЛАВНАЯ ЛОГИКА
    // ============================================================
    private async void RunSorting(object sender, EventArgs e)
    {
      if (_isRunning) return;

      _isRunning = true;
      try
      {
        // 1. Данные. Для обычного ручного ввода грид является источником
        // истины: перечитываем его, если данных не больше лимита строк.
        // Большие массивы (краш-тест) синхронизируются событиями грида.
        if (currentData == null || currentData.Count <= GRID_ROW_LIMIT)
          currentData = ReadDataFromGrid();

        if (currentData.Count == 0)
        {
          MessageBox.Show("Нет данных для сортировки!", "Ошибка",
              MessageBoxButtons.OK, MessageBoxIcon.Warning);
          return;
        }

        if (chkIntegerOnly.Checked)
        {
          currentData = currentData.Select(v => Math.Round(v)).ToList();
          LoadDataToGrid(currentData);
        }

        // 2. Алгоритмы
        var selected = GetSelectedAlgorithms();
        if (selected.Count == 0)
        {
          MessageBox.Show("Выберите хотя бы один алгоритм!", "Ошибка",
              MessageBoxButtons.OK, MessageBoxIcon.Warning);
          return;
        }

        // BOGO на 50 000 элементах практически не завершается — не вешаем UI.
        if (currentData.Count > BOGO_MAX_ELEMENTS &&
            selected.Any(a => a is BogoSort))
        {
          MessageBox.Show(
              $"BOGO отключён для массивов больше {BOGO_MAX_ELEMENTS} элементов: " +
              "он не успеет завершиться за разумное время.",
              "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
          selected = selected.Where(a => !(a is BogoSort)).ToList();
        }

        if (selected.Count == 0) return;

        bool ascending = rbAscending.Checked;

        // 3. Лимиты (KeyPress уже запретил буквы, Validating ловит вставку)
        int bogoLimit;
        if (!ValidationService.TryParseInt(txtBogoLimit.Text, out bogoLimit) ||
            bogoLimit <= 0)
        {
          MessageBox.Show("Лимит BOGO должен быть целым числом больше 0!",
              "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
          return;
        }

        int generalLimit;
        if (!ValidationService.TryParseInt(txtGeneralLimit.Text, out generalLimit) ||
            generalLimit < 0)
        {
          MessageBox.Show("Общий лимит должен быть целым числом ≥ 0!",
              "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
          return;
        }

        // 4. Визуализатор
        if (visualizer == null)
          visualizer = new SortVisualizer(visualizationPanel);

        bool animate = chkAnimate.Checked;
        if (animate && currentData.Count > 100)
        {
          MessageBox.Show(
              "Анимация только для массивов ≤ 100 элементов.",
              "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
          animate = false;
        }

        // 5. Блокировка UI
        ToggleUIEnabled(false);
        dataGridViewResults.Rows.Clear();
        visualizer.Clear();
        tabControlSorted.TabPages.Clear();
        progressBar.Maximum = selected.Count;
        progressBar.Value = 0;

        var results = new List<SortResult>();
        var allSnapshots = new List<List<List<double>>>();

        // Все списки выровнены по индексу алгоритма (включая неудачные),
        // чтобы анимация не смешивала кадры разных алгоритмов.
        var allDatasets = new List<List<double>>();
        var allNames = new List<string>();
        var allColors = new List<Color>();
        var animationIndices = new List<int>();

        // ============================================================
        // ЭТАП 1: последовательная сортировка
        // ============================================================
        for (int i = 0; i < selected.Count; i++)
        {
          var algorithm = selected[i];
          statusLabel.Text = $"Выполняется: {algorithm.Name}...";
          Application.DoEvents();

          var localAlg = algorithm;
          var localData = new List<double>(currentData);
          var localAsc = ascending;
          var localBogoLimit = bogoLimit;
          var localGeneralLimit = generalLimit;
          var localAnimate = animate;
          var localColor = ColorPalette.Get(i);

          List<List<double>> snapshots = null;
          int snapshotStep = 1;
          if (localAnimate)
          {
            snapshots = new List<List<double>>();
            snapshots.Add(new List<double>(localData));

            int estimated = localAlg is BogoSort
                ? localBogoLimit
                : EstimateIterations(localData.Count, localGeneralLimit);
            snapshotStep = Math.Max(1, estimated / ANIMATION_MAX_FRAMES);
          }

          var taskResult = await Task.Run(() =>
          {
            int lastIteration = 0;
            Action<List<double>, int> onIter = (snap, it) =>
            {
              lastIteration = it;

              // Прореживаем кадры: 50 000 итераций BOGO не должны
              // превратиться в 50 000 копий массива в памяти.
              if (localAnimate && snapshots != null &&
                  (it == 0 || it % snapshotStep == 0))
                snapshots.Add(new List<double>(snap));
            };

            int maxIter;
            if (localAlg is BogoSort)
              maxIter = localBogoLimit;
            else
              maxIter = localGeneralLimit;

            var swLocal = System.Diagnostics.Stopwatch.StartNew();
            List<double> sorted = null;
            int iterCount = 0;
            Exception captured = null;

            try
            {
              var sortResult = localAlg.Sort(
                  localData, localAsc, onIter, maxIter);

              sorted = sortResult.Item1;
              iterCount = sortResult.Item2;
            }
            catch (Exception ex) { captured = ex; }

            swLocal.Stop();

            // Гарантированно добавляем финальный кадр.
            if (localAnimate && snapshots != null && sorted != null &&
                (lastIteration % snapshotStep != 0))
              snapshots.Add(new List<double>(sorted));

            bool actuallySorted = IsReallySorted(sorted, localAsc);

            string errorMsg = null;
            if (captured != null) errorMsg = captured.Message;
            else if (sorted == null) errorMsg = "Алгоритм вернул null";
            else if (!actuallySorted)
            {
              errorMsg = maxIter > 0
                  ? "Массив не отсортирован (лимит исчерпан)"
                  : "Массив не отсортирован";
            }

            var sr = new SortResult
            {
              AlgorithmName = localAlg.Name,
              ElapsedMilliseconds = swLocal.Elapsed.TotalMilliseconds,
              Iterations = iterCount,
              ElementCount = localData.Count,
              Success = captured == null && sorted != null && actuallySorted,
              ErrorMessage = errorMsg
            };

            return Tuple.Create(sorted, sr, snapshots);
          });

          List<double> finalData = taskResult.Item1;
          SortResult sortResultItem = taskResult.Item2;
          List<List<double>> snaps = taskResult.Item3;

          results.Add(sortResultItem);
          allSnapshots.Add(snaps);
          allDatasets.Add(finalData);
          allNames.Add(algorithm.Name);
          allColors.Add(localColor);

          if (sortResultItem.Success && snaps != null && snaps.Count > 0 &&
              finalData != null && finalData.Count > 0)
            animationIndices.Add(i);

          AddSortedArrayTab(
              algorithm.Name,
              finalData,
              sortResultItem.Success,
              sortResultItem.Iterations,
              sortResultItem.ElapsedMilliseconds);

          AddResultRow(sortResultItem);
          progressBar.Value = i + 1;
          Application.DoEvents();
        }

        // Переключаемся на вкладку с отсортированными массивами
        tabControl.SelectedIndex = 1;

        // ============================================================
        // ЭТАП 2: визуализация
        // ============================================================
        if (animate && animationIndices.Count > 0)
        {
          await PlayParallelAnimation(
              allSnapshots, allDatasets, allNames, allColors, animationIndices);
        }
        else
        {
          var chartDatasets = new List<List<double>>();
          var chartNames = new List<string>();
          var chartColors = new List<Color>();

          for (int i = 0; i < results.Count; i++)
          {
            if (results[i].Success && allDatasets[i] != null)
            {
              chartDatasets.Add(allDatasets[i]);
              chartNames.Add(allNames[i]);
              chartColors.Add(allColors[i]);
            }
          }

          if (chartDatasets.Count > 0)
            visualizer.DrawMultiple(chartDatasets, chartNames, chartColors);
        }

        // ============================================================
        // Самый быстрый
        // ============================================================
        var successResults = results.Where(r => r.Success).ToList();
        if (successResults.Count > 0)
        {
          var fastest = successResults
              .OrderBy(r => r.ElapsedMilliseconds).First();

          lblFastest.Text =
              $"⚡ Самый быстрый: {fastest.AlgorithmName} " +
              $"({fastest.ElapsedMilliseconds:F2} мс)";
        }
        else
        {
          lblFastest.Text = "⚡ Самый быстрый: —";
        }

        statusLabel.Text =
            $"Готово. Отсортировано: {results.Count(r => r.Success)} из {results.Count} " +
            $"({currentData.Count} элементов)";
      }
      finally
      {
        _isRunning = false;
        ToggleUIEnabled(true);
      }
    }

    private static int EstimateIterations(int count, int limit)
    {
      if (limit > 0) return limit;

      // Грубая верхняя оценка для прореживания кадров анимации.
      long estimate = (long)count * count;
      if (estimate < 1) estimate = 1;
      if (estimate > ANIMATION_MAX_FRAMES * 1000L)
        estimate = ANIMATION_MAX_FRAMES * 1000L;
      return (int)estimate;
    }

    // ============================================================
    //  НОВЫЙ МЕТОД: добавление вкладки с отсортированным массивом
    // ============================================================
    private void AddSortedArrayTab(
        string algorithmName,
        List<double> sortedData,
        bool success,
        int iterations,
        double elapsedMs)
    {
      // Формируем заголовок вкладки
      string tabTitle = success
          ? $"{algorithmName} ✓"
          : $"{algorithmName} ⚠";

      // Ограничиваем длину заголовка
      if (tabTitle.Length > 20)
        tabTitle = tabTitle.Substring(0, 18) + "…";

      var tab = new TabPage(tabTitle);

      // Если неуспех — жёлтый фон
      if (!success)
        tab.BackColor = Color.LightYellow;

      // Заголовок-описание сверху
      var lblInfo = new Label
      {
        Dock = DockStyle.Top,
        Height = 22,
        Text = success
              ? $"Итераций: {iterations}, время: {elapsedMs:F2} мс"
              : $"НЕ ЗАВЕРШЕНО (итераций: {iterations}, время: {elapsedMs:F2} мс)",
        Font = new Font("Segoe UI", 8, FontStyle.Italic),
        ForeColor = success ? Color.DarkGreen : Color.DarkRed,
        Padding = new Padding(5, 3, 0, 0)
      };

      // Таблица с массивом
      var grid = new DataGridView
      {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        RowHeadersVisible = false
      };
      grid.Columns.Add("Index", "#");
      grid.Columns.Add("Value", "Значение");
      grid.Columns[0].Width = 40;

      if (sortedData != null)
      {
        for (int i = 0; i < sortedData.Count; i++)
        {
          grid.Rows.Add(i + 1, sortedData[i]);
        }
      }
      else
      {
        grid.Rows.Add("—", "Нет данных");
      }

      // Порядок добавления: сначала grid, потом label (чтобы label был сверху)
      tab.Controls.Add(grid);
      tab.Controls.Add(lblInfo);

      tabControlSorted.TabPages.Add(tab);
    }

    // ============================================================
    //  Проверка корректности
    // ============================================================
    private bool IsReallySorted(List<double> data, bool ascending)
    {
      if (data == null || data.Count < 2) return true;

      for (int i = 1; i < data.Count; i++)
      {
        if (ascending ? data[i - 1] > data[i] : data[i - 1] < data[i])
          return false;
      }
      return true;
    }

    // ============================================================
    //  Параллельная анимация
    // ============================================================
    private async Task PlayParallelAnimation(
        List<List<List<double>>> allSnapshots,
        List<List<double>> allDatasets,
        List<string> allNames,
        List<Color> allColors,
        List<int> algorithmIndices)
    {
      if (algorithmIndices == null || algorithmIndices.Count == 0) return;

      int m = algorithmIndices.Count;

      var vSnapshots = new List<List<List<double>>>(m);
      var vNames = new List<string>(m);
      var vColors = new List<Color>(m);
      var vFinal = new List<List<double>>(m);

      foreach (int idx in algorithmIndices)
      {
        if (idx >= allSnapshots.Count || allSnapshots[idx] == null ||
            allSnapshots[idx].Count == 0 || idx >= allDatasets.Count ||
            allDatasets[idx] == null)
          continue;

        vSnapshots.Add(allSnapshots[idx]);
        vNames.Add(allNames[idx]);
        vColors.Add(allColors[idx]);
        vFinal.Add(allDatasets[idx]);
      }

      m = vSnapshots.Count;
      if (m == 0) return;

      int maxFrames = 0;
      for (int i = 0; i < m; i++)
      {
        if (vSnapshots[i].Count > maxFrames)
          maxFrames = vSnapshots[i].Count;
      }

      if (maxFrames == 0) return;

      var currentFrames = new List<List<double>>(m);
      var currentIndices = new List<int>(m);
      var totalFrames = new List<int>(m);
      var finished = new List<bool>(m);

      for (int i = 0; i < m; i++)
      {
        currentFrames.Add(new List<double>(vSnapshots[i][0]));
        currentIndices.Add(0);
        totalFrames.Add(vSnapshots[i].Count);
        finished.Add(false);
      }

      int globalTotalSteps = Math.Min(ANIMATION_MAX_FRAMES, maxFrames);

      int baseDelay = ANIMATION_BASE_DELAY -
                      trkAnimationSpeed.Value * ANIMATION_STEP_DELAY;
      if (baseDelay < 5) baseDelay = 5;

      for (int step = 0; step < globalTotalSteps; step++)
      {
        double t = globalTotalSteps > 1
            ? (double)step / (globalTotalSteps - 1)
            : 1.0;

        bool allDone = true;

        for (int i = 0; i < m; i++)
        {
          int total = totalFrames[i];
          if (total == 0) continue;

          int frame = (int)(t * (total - 1));
          if (frame >= total) frame = total - 1;
          if (frame < 0) frame = 0;

          currentIndices[i] = frame;
          currentFrames[i] = new List<double>(vSnapshots[i][frame]);

          if (frame >= total - 1)
            finished[i] = true;
          else
            allDone = false;
        }

        visualizer.DrawAnimationFrame(
            currentFrames, vNames,
            currentIndices, totalFrames,
            vColors, finished);

        statusLabel.Text = $"Анимация: кадр {step + 1}/{globalTotalSteps}";

        await Task.Delay(baseDelay);

        if (allDone) break;
      }

      // Финальный кадр строго из результата соответствующего алгоритма.
      for (int k = 0; k < m; k++)
      {
        finished[k] = true;
        currentFrames[k] = new List<double>(vFinal[k]);
        currentIndices[k] = totalFrames[k];
      }

      visualizer.DrawAnimationFrame(
          currentFrames, vNames,
          currentIndices, totalFrames,
          vColors, finished);

      await Task.Delay(500);
    }

    // ================== Вспомогательные методы ==================
    private List<double> ReadDataFromGrid()
    {
      var result = new List<double>();

      foreach (DataGridViewRow row in dataGridViewInput.Rows)
      {
        if (row.IsNewRow) continue;
        var cell = row.Cells[0].Value;
        if (cell == null) continue;

        string text = cell.ToString().Trim();
        if (string.IsNullOrWhiteSpace(text)) continue;

        double value;
        if (ValidationService.TryParseDouble(text, out value))
          result.Add(value);
      }

      return result;
    }

    private void LoadDataToGrid(List<double> data)
    {
      _syncingGrid = true;
      try
      {
        dataGridViewInput.Rows.Clear();

        int show = Math.Min(data.Count, GRID_ROW_LIMIT);
        for (int i = 0; i < show; i++)
          dataGridViewInput.Rows.Add(data[i]);

        statusLabel.Text = data.Count > GRID_ROW_LIMIT
            ? $"Показано {show} из {data.Count} элементов"
            : $"Данных: {data.Count}";
      }
      finally
      {
        _syncingGrid = false;
      }
    }

    private List<ISortAlgorithm> GetSelectedAlgorithms()
    {
      var selected = new List<ISortAlgorithm>();

      if (chkBubble.Checked) selected.Add(algorithms[0]);
      if (chkShaker.Checked) selected.Add(algorithms[1]);
      if (chkInsertion.Checked) selected.Add(algorithms[2]);
      if (chkQuick.Checked) selected.Add(algorithms[3]);
      if (chkBogo.Checked) selected.Add(algorithms[4]);

      return selected;
    }

    private void AddResultRow(SortResult result)
    {
      string status;
      Color backColor = Color.White;

      if (result.Success)
      {
        status = "OK";
      }
      else if (!string.IsNullOrEmpty(result.ErrorMessage) &&
               result.ErrorMessage.Contains("лимит"))
      {
        status = "Не завершено";
        backColor = Color.LightYellow;
      }
      else
      {
        status = "Ошибка";
        backColor = Color.MistyRose;
      }

      int index = dataGridViewResults.Rows.Add(
          result.AlgorithmName,
          result.ElapsedMilliseconds.ToString("F2"),
          result.Iterations.ToString(),
          result.ElementCount.ToString(),
          status);

      if (!result.Success)
      {
        dataGridViewResults.Rows[index].DefaultCellStyle.BackColor = backColor;

        if (!string.IsNullOrEmpty(result.ErrorMessage))
          dataGridViewResults.Rows[index].Cells[4].ToolTipText =
              result.ErrorMessage;
      }
    }

    private void ToggleUIEnabled(bool enabled)
    {
      menuStrip.Enabled = enabled;
      dataGridViewInput.Enabled = enabled;
      algorithmPanel.Enabled = enabled;
      Cursor = enabled ? Cursors.Default : Cursors.WaitCursor;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
      if (keyData == (Keys.Control | Keys.R))
      {
        RunSorting(null, EventArgs.Empty);
        return true;
      }
      if (keyData == (Keys.Control | Keys.G))
      {
        GenerateData(null, EventArgs.Empty);
        return true;
      }
      if (keyData == (Keys.Control | Keys.Delete))
      {
        ClearAll(null, EventArgs.Empty);
        return true;
      }
      return base.ProcessCmdKey(ref msg, keyData);
    }
  }
}