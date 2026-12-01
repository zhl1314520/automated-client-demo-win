using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace WpfClient;

public partial class MainWindow : Window
{
    private int _wizardStep = 1;
    private readonly List<string> _uploadedFiles = new();

    public MainWindow()
    {
        InitializeComponent();
        NavigateTo("login");
    }

    // ========== Navigation ==========

    private void NavigateToPage(object sender, RoutedEventArgs e)
    {
        var btn = (Button)sender;
        NavigateTo(btn.Name.Replace("Btn", "").Replace("Page", "").ToLower());
    }

    private void NavigateTo(string pageName)
    {
        ContentArea.Content = pageName switch
        {
            "login" => BuildLoginPage(),
            "dashboard" => BuildDashboardPage(),
            "settings" => BuildSettingsPage(),
            "filemanager" => BuildFileManagerPage(),
            "dialogs" => BuildDialogPage(),
            "wizard" => BuildWizardPage(),
            _ => new TextBlock { Text = "Unknown page", Margin = new Thickness(16) }
        };
    }

    // =============================================
    //  PAGE 1 - LOGIN / REGISTER
    // =============================================

    private StackPanel BuildLoginPage()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 32, 0) };
        panel.Children.Add(new TextBlock { Text = "Login / Register", Style = (Style)FindResource("SectionHeaderStyle") });

        // Tabs
        var tabGroup = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
        Button loginTab = new Button { Content = "Login", Padding = new Thickness(16, 6), Background = Brushes.Blue, Foreground = Brushes.White };
        Button regTab = new Button { Content = "Register", Padding = new Thickness(16, 6), Background = Brushes.LightGray, Foreground = Brushes.Black };
        tabGroup.Children.Add(loginTab);
        tabGroup.Children.Add(regTab);
        panel.Children.Add(tabGroup);

        // Username
        panel.Children.Add(new TextBlock { Text = "Username", Style = (Style)FindResource("LabelStyle") });
        TextBox txtUsername = new TextBox { Name = "txtUsername", MinWidth = 300 };
        panel.Children.Add(txtUsername);

        // Password
        panel.Children.Add(new TextBlock { Text = "Password", Style = (Style)FindResource("LabelStyle") });
        PasswordBox txtPassword = new PasswordBox { Name = "txtPassword", MinWidth = 300, Height = 32 };
        panel.Children.Add(txtPassword);

        // Remember me + Forgot password line
        var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 16) };
        CheckBox chkRemember = new CheckBox { Content = "Remember me", Name = "chkRemember" };
        TextBlock lnkForgot = new TextBlock
        {
            Text = "Forgot password?", Foreground = Brushes.Blue, Cursor = Cursors.Hand,
            Margin = new Thickness(16, 0, 0, 0)
        };
        lnkForgot.MouseEnter += (s, e) => ((TextBlock)s).Foreground = Brushes.DarkBlue;
        lnkForgot.MouseLeave += (s, e) => ((TextBlock)s).Foreground = Brushes.Blue;
        line.Children.Add(chkRemember);
        line.Children.Add(lnkForgot);
        panel.Children.Add(line);

        // Status message
        TextBlock lblStatus = new TextBlock { Name = "lblLoginStatus", Foreground = Brushes.Red, Margin = new Thickness(0, 8, 0, 8) };
        panel.Children.Add(lblStatus);

        // Submit button
        Button btnLogin = new Button
        {
            Content = "Login", Name = "btnLoginSubmit", Style = (Style)FindResource("PrimaryButtonStyle"), MinWidth = 120
        };
        btnLogin.Click += (s, e) =>
        {
            bool valid = true;
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                lblStatus.Text = "Please enter your username.";
                valid = false;
            }
            else if (txtPassword.Password.Length < 4)
            {
                lblStatus.Text = "Password must be at least 4 characters.";
                valid = false;
            }
            else
            {
                lblStatus.Text = $"Logged in as '{txtUsername.Text}'! (demo)";
                lblStatus.Foreground = Brushes.Green;
                valid = true;
            }
            if (!valid) lblStatus.Foreground = Brushes.Red;
        };
        panel.Children.Add(btnLogin);

        // Divider
        panel.Children.Add(new Rectangle { Height = 1, Fill = Brushes.LightGray, Margin = new Thickness(0, 24, 0, 16) });

        // Register section
        panel.Children.Add(new TextBlock { Text = "New here? Register", Style = (Style)FindResource("SectionHeaderStyle") });
        panel.Children.Add(new TextBlock { Text = "Email", Style = (Style)FindResource("LabelStyle") });
        TextBox txtEmail = new TextBox { Name = "txtRegEmail", MinWidth = 300 };
        panel.Children.Add(txtEmail);
        panel.Children.Add(new TextBlock { Text = "Confirm Email", Style = (Style)FindResource("LabelStyle") });
        TextBox txtConfirmEmail = new TextBox { Name = "txtConfirmEmail", MinWidth = 300 };
        panel.Children.Add(txtConfirmEmail);

        Button btnRegister = new Button
        {
            Content = "Register", Name = "btnRegisterSubmit", Style = (Style)FindResource("PrimaryButtonStyle"),
            MinWidth = 120, Margin = new Thickness(0, 8, 0, 0)
        };
        btnRegister.Click += (s, e) =>
        {
            if (txtEmail.Text != txtConfirmEmail.Text)
            {
                MessageBox.Show("Emails do not match!", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            MessageBox.Show($"Registration successful for '{txtEmail.Text}'!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        };
        panel.Children.Add(btnRegister);

        return panel;
    }

    // =============================================
    //  PAGE 2 - DASHBOARD (data table with CRUD)
    // =============================================

    private StackPanel BuildDashboardPage()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 32, 0) };
        panel.Children.Add(new TextBlock { Text = "Data Dashboard", Style = (Style)FindResource("SectionHeaderStyle") });

        // Toolbar
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        toolbar.Children.Add(new TextBlock { Text = "Search:", Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = Center, FontSize = 13 });
        TextBox txtSearch = new TextBox { Name = "txtSearch", MinWidth = 200, Margin = new Thickness(0, 0, 12, 0) };
        toolbar.Children.Add(txtSearch);

        ComboBox cboSort = new ComboBox { Name = "cboSort", MinWidth = 150 };
        cboSort.Items.Add(new MenuItem { Header = "Name A-Z" });
        cboSort.Items.Add(new MenuItem { Header = "Name Z-A" });
        cboSort.Items.Add(new MenuItem { Header = "Newest First" });
        toolbar.Children.Add(cboSort);

        Button btnAdd = new Button { Content = "+ Add Item", Style = (Style)FindResource("PrimaryButtonStyle"), Margin = new Thickness(12, 0, 0, 0) };
        toolbar.Children.Add(btnAdd);
        panel.Children.Add(toolbar);

        // DataGrid
        DataGrid grdData = new DataGrid
        {
            Name = "grdData", IsReadOnly = true, AutoGenerateColumns = false, CanUserAddRows = false,
            SelectionMode = Extended, RowHeight = 30, Margin = new Thickness(0, 0, 0, 12)
        };
        grdData.Columns.Add(new DataGridTextColumn { Header = "ID", Binding = new Binding("Id"), Width = 60 });
        grdData.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = 200 });
        grdData.Columns.Add(new DataGridTextColumn { Header = "Category", Binding = new Binding("Category"), Width = 120 });
        grdData.Columns.Add(new DataGridTextColumn { Header = "Status", Binding = new Binding("Status"), Width = 100 });
        grdData.Columns.Add(new DataGridTextColumn { Header = "Created At", Binding = new Binding("CreatedAt"), Width = 140 });

        var sampleData = new[]
        {
            new { Id = 1, Name = "Alpha Project", Category = "Engineering", Status = "Active", CreatedAt = "2026-01-15" },
            new { Id = 2, Name = "Beta Module",   Category = "Design",     Status = "Pending", CreatedAt = "2026-03-22" },
            new { Id = 3, Name = "Gamma API",     Category = "Backend",    Status = "Completed", CreatedAt = "2026-06-01" },
            new { Id = 4, Name = "Delta Portal",  Category = "Frontend",   Status = "Active", CreatedAt = "2026-09-10" },
            new { Id = 5, Name = "Epsilon SDK",   Category = "Library",    Status = "Deprecated", CreatedAt = "2025-11-05" },
        };
        grdData.ItemsSource = sampleData;
        panel.Children.Add(grdData);

        // Footer actions
        var footer = new StackPanel { Orientation = Orientation.Horizontal };
        footer.Children.Add(new TextBlock { Text = "Page 1 of 1  ", VerticalAlignment = Center });
        footer.Children.Add(new Button { Content = "<<", Padding = new Thickness(8, 4), Margin = new Thickness(0, 0, 4, 0) });
        footer.Children.Add(new Button { Content = "<", Padding = new Thickness(8, 4), Margin = new Thickness(0, 0, 12, 0) });
        footer.Children.Add(new Button { Content = ">", Padding = new Thickness(8, 4), Margin = new Thickness(0, 0, 12, 0) });
        footer.Children.Add(new Button { Content = ">>", Padding = new Thickness(8, 4) });
        panel.Children.Add(footer);

        return panel;
    }

    // =============================================
    //  PAGE 3 - SETTINGS
    // =============================================

    private StackPanel BuildSettingsPage()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 32, 0) };
        panel.Children.Add(new TextBlock { Text = "Settings", Style = (Style)FindResource("SectionHeaderStyle") });

        // Section: Appearance
        panel.Children.Add(new TextBlock { Text = "Appearance", Style = (Style)FindResource("SectionHeaderStyle") });

        // Theme dropdown
        panel.Children.Add(new TextBlock { Text = "Theme", Style = (Style)FindResource("LabelStyle") });
        ComboBox cboTheme = new ComboBox { Name = "cboTheme", MinWidth = 200 };
        cboTheme.Items.Add("Light");
        cboTheme.Items.Add("Dark");
        cboTheme.Items.Add("System Default");
        cboTheme.SelectedIndex = 0;
        panel.Children.Add(cboTheme);

        // Font size slider
        panel.Children.Add(new TextBlock { Text = "Font Size", Style = (Style)FindResource("LabelStyle") });
        Slider slFontSize = new Slider
        {
            Name = "slFontSize", Minimum = 10, Maximum = 24, Value = 14, IsSnapToTickEnabled = true, TickFrequency = 2,
            TickPlacement = BottomRight, Width = 300, HorizontalAlignment = HorizontalAlignment.Left
        };
        TextBlock lblFontSize = new TextBlock { Name = "lblFontSize", Text = "14", Width = 30, Margin = new Thickness(8, 0, 0, 0) };
        slFontSize.ValueChanged += (s, e) => lblFontSize.Text = ((int)e.NewValue).ToString();
        panel.Children.Add(slFontSize);
        panel.Children.Add(lblFontSize);

        // Section: Preferences
        panel.Children.Add(new TextBlock { Text = "Preferences", Style = (Style)FindResource("SectionHeaderStyle"), Margin = new Thickness(0, 16, 0, 8) });

        ToggleSwitch chkAutoSave = new ToggleSwitch { Name = "chkAutoSave", Content = "Auto Save", IsOn = true };
        ToggleSwitch chkNotifications = new ToggleSwitch { Name = "chkNotifications", Content = "Show Notifications", IsOn = true };
        ToggleSwitch chkAnalytics = new ToggleSwitch { Name = "chkAnalytics", Content = "Send Usage Analytics", IsOn = false };

        panel.Children.Add(chkAutoSave);
        panel.Children.Add(chkNotifications);
        panel.Children.Add(chkAnalytics);

        // Radio group
        panel.Children.Add(new TextBlock { Text = "Default Language", Style = (Style)FindResource("LabelStyle"), Margin = new Thickness(0, 12, 0, 4) });
        var radioGroup = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        RadioButton rbZh = new RadioButton { Content = "Chinese", GroupName = "language", IsChecked = true, Name = "rbZh", Margin = new Thickness(0, 0, 16, 0) };
        RadioButton rbEn = new RadioButton { Content = "English", GroupName = "language", Name = "rbEn" };
        RadioButton rbJa = new RadioButton { Content = "Japanese", GroupName = "language", Name = "rbJa" };
        radioGroup.Children.Add(rbZh);
        radioGroup.Children.Add(rbEn);
        radioGroup.Children.Add(rbJa);
        panel.Children.Add(radioGroup);

        // Save button
        Button btnSave = new Button
        {
            Content = "Save Settings", Name = "btnSaveSettings", Style = (Style)FindResource("PrimaryButtonStyle"),
            MinWidth = 120, Margin = new Thickness(0, 12, 0, 0)
        };
        btnSave.Click += (s, e) => MessageBox.Show("Settings saved successfully!", "Saved", MessageBoxButton.OK, MessageBoxImage.Information);
        panel.Children.Add(btnSave);

        return panel;
    }

    // =============================================
    //  PAGE 4 - FILE MANAGER
    // =============================================

    private StackPanel BuildFileManagerPage()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 32, 0) };
        panel.Children.Add(new TextBlock { Text = "File Manager", Style = (Style)FindResource("SectionHeaderStyle") });

        // Upload area
        panel.Children.Add(new TextBlock { Text = "Upload Files", Style = (Style)FindResource("SectionHeaderStyle"), Margin = new Thickness(0, 0, 0, 8) });

        Border bdDropZone = new Border
        {
            Name = "bdDropZone", BorderBrush = Brushes.Gray, BorderThickness = new Thickness(2),
            Padding = new Thickness(32, 20), CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 16), MinHeight = 100
        };
        bdDropZone.Child = new TextBlock
        {
            Text = "Click to select files (or drag & drop)",
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Foreground = Brushes.Gray, FontSize = 14
        };
        bdDropZone.MouseLeftButtonDown += (s, e) =>
        {
            var ofd = new OpenFileDialog { Filter = "All Files|*.*|Text Files|*.txt|Images|*.png;*.jpg;*.gif" };
            if (ofd.ShowDialog() == true)
            {
                _uploadedFiles.Add(System.IO.Path.GetFileName(ofd.FileName));
                UpdateFileList(panel);
            }
        };
        panel.Children.Add(bdDropZone);

        // File list
        TextBlock lblFileCount = new TextBlock { Name = "lblFileCount", Text = "No files uploaded.", Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 8) };
        panel.Children.Add(lblFileCount);
        panel.Children.Add(new Separator { Margin = new Thickness(0, 0, 0, 12) });

        // Uploaded files container
        StackPanel pnlFiles = new StackPanel { Name = "pnlFiles" };
        panel.Children.Add(pnlFiles);

        // Progress bar (hidden by default)
        ProgressBar prgUpload = new ProgressBar
        {
            Name = "prgUpload", Height = 6, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 8, 0, 8)
        };
        panel.Children.Add(prgUpload);

        return panel;
    }

    private void UpdateFileList(StackPanel panel)
    {
        var pnlFiles = (StackPanel)panel.FindName("pnlFiles");
        if (pnlFiles == null) return;
        pnlFiles.Children.Clear();

        foreach (var file in _uploadedFiles)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 2) };
            row.Children.Add(new TextBlock { Text = $"[FILE] {file}", Margin = new Thickness(0, 0, 12, 0), FontSize = 13 });
            row.Children.Add(new Button { Content = "X", Padding = new Thickness(6, 2), Style = (Style)FindResource("DangerButtonStyle") });
            pnlFiles.Children.Add(row);
        }

        var lbl = (TextBlock)panel.FindName("lblFileCount");
        if (lbl != null) lbl.Text = $"{_uploadedFiles.Count} file(s) uploaded.";
    }

    // =============================================
    //  PAGE 5 - DIALOGS
    // =============================================

    private StackPanel BuildDialogPage()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 32, 0) };
        panel.Children.Add(new TextBlock { Text = "Dialog & Toast Demo", Style = (Style)FindResource("SectionHeaderStyle") });

        // Confirm dialog
        var grpConfirm = new StackPanel { Orientation = Orientation.Horizontal };
        grpConfirm.Children.Add(new TextBlock { Text = "Confirm dialog:", VerticalAlignment = Center, Margin = new Thickness(0, 0, 12, 0) });
        Button btnConfirm = new Button
        {
            Content = "Show Confirm", Name = "btnConfirm", Style = (Style)FindResource("PrimaryButtonStyle"),
            MinWidth = 130, Margin = new Thickness(0, 0, 12, 0)
        };
        btnConfirm.Click += (s, e) =>
        {
            var result = MessageBox.Show(
                "Are you sure you want to proceed?\n(This simulates an action confirmation.)",
                "Confirm Action", MessageBoxButton.YesNo, MessageBoxImage.Question);
            MessageBox.Show($"User chose: {result}", "Result", MessageBoxButton.OK, MessageBoxImage.Information);
        };
        grpConfirm.Children.Add(btnConfirm);
        panel.Children.Add(grpConfirm);

        // Error dialog
        var grpError = new StackPanel { Orientation = Orientation.Horizontal };
        grpError.Children.Add(new TextBlock { Text = "Error dialog:", VerticalAlignment = Center, Margin = new Thickness(0, 0, 12, 0) });
        Button btnError = new Button
        {
            Content = "Show Error", Name = "btnErrorDialog", Style = (Style)FindResource("DangerButtonStyle"),
            MinWidth = 130, Margin = new Thickness(0, 0, 12, 0)
        };
        btnError.Click += (s, e) => MessageBox.Show(
            "Something went wrong!\nCheck your configuration and try again.",
            "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        grpError.Children.Add(btnError);
        panel.Children.Add(grpError);

        // Information dialog
        var grpInfo = new StackPanel { Orientation = Orientation.Horizontal };
        grpInfo.Children.Add(new TextBlock { Text = "Info dialog:", VerticalAlignment = Center, Margin = new Thickness(0, 0, 12, 0) });
        Button btnInfo = new Button
        {
            Content = "Show Info", Name = "btnInfoDialog", Style = (Style)FindResource("PrimaryButtonStyle"),
            MinWidth = 130, Margin = new Thickness(0, 0, 12, 0)
        };
        btnInfo.Click += (s, e) => MessageBox.Show(
            "This is an informational message.\nNothing to worry about.",
            "Information", MessageBoxButton.OK, MessageBoxImage.Information);
        grpInfo.Children.Add(btnInfo);
        panel.Children.Add(grpInfo);

        // Custom modal window demo
        panel.Children.Add(new Separator { Margin = new Thickness(0, 16, 0, 8) });
        panel.Children.Add(new TextBlock { Text = "Custom Modal Window", Style = (Style)FindResource("SectionHeaderStyle") });

        Button btnCustomModal = new Button
        {
            Content = "Open Modal Window", Name = "btnCustomModal", Style = (Style)FindResource("PrimaryButtonStyle"),
            MinWidth = 160, Margin = new Thickness(0, 0, 0, 12)
        };
        btnCustomModal.Click += (s, e) =>
        {
            var win = new Window
            {
                Title = "Custom Modal", Width = 400, Height = 250,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this
            };
            var content = new StackPanel { Margin = new Thickness(20) };
            content.Children.Add(new TextBlock { Text = "Custom Modal Window", FontSize = 16, Margin = new Thickness(0, 0, 0, 16) });

            TextBox txtInput = new TextBox { Name = "txtModalInput", MinWidth = 300, Margin = new Thickness(0, 0, 0, 8) };
            content.Children.Add(new TextBlock { Text = "Enter something:", Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 4) });
            content.Children.Add(txtInput);

            Button btnOk = new Button { Content = "OK", Style = (Style)FindResource("PrimaryButtonStyle"), MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
            btnCancel = new Button { Content = "Cancel", Padding = new Thickness(16, 6) };
            btnCancel.Click += (ss, ee) => win.Close();
            btnOk.Click += (ss, ee) => { win.DialogResult = true; win.Close(); };

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            btnRow.Children.Add(btnOk);
            btnRow.Children.Add(btnCancel);
            content.Children.Add(btnRow);

            win.Content = content;
            win.ShowDialog();
        };
        panel.Children.Add(btnCustomModal);

        // Toast notifications
        panel.Children.Add(new Separator { Margin = new Thickness(0, 16, 0, 8) });
        panel.Children.Add(new TextBlock { Text = "Toast Notifications", Style = (Style)FindResource("SectionHeaderStyle") });

        Button btnToast = new Button
        {
            Content = "Trigger Toast", Name = "btnToastDemo", Style = (Style)FindResource("PrimaryButtonStyle"),
            MinWidth = 140
        };
        btnToast.Click += (s, e) => MessageBox.Show(
            "Toast: Operation completed successfully!",
            "Notification", MessageBoxButton.OK, MessageBoxImage.None);
        panel.Children.Add(btnToast);

        return panel;
    }

    private Button btnCancel;

    // =============================================
    //  PAGE 6 - MULTI-STEP WIZARD
    // =============================================

    private StackPanel BuildWizardPage()
    {
        _wizardStep = 1;
        var panel = new StackPanel { Margin = new Thickness(0, 0, 32, 0) };
        panel.Children.Add(new TextBlock { Text = "Multi-step Form Wizard", Style = (Style)FindResource("SectionHeaderStyle") });

        Panel pnlSteps = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 24) };
        panel.Children.Add(pnlSteps);

        Panel pnlStepContent = new StackPanel { Name = "pnlStepContent" };
        panel.Children.Add(pnlStepContent);

        WrapPanel pnlButtons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 24, 0, 0) };
        panel.Children.Add(pnlButtons);

        RenderWizardStep(panel, pnlSteps, pnlStepContent, pnlButtons, 1);
        return panel;
    }

    private void RenderWizardStep(StackPanel panel, Panel pnlSteps, Panel pnlContent, WrapPanel pnlButtons, int step)
    {
        _wizardStep = step;
        pnlSteps.Children.Clear();
        pnlContent.Children.Clear();
        pnlButtons.Children.Clear();

        for (int i = 1; i <= 3; i++)
        {
            var circle = new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(2),
                BorderBrush = i <= step ? Brushes.Blue : Brushes.LightGray
            };
            circle.Background = i < step ? Brushes.Blue : Brushes.White;
            circle.Child = new TextBlock
            {
                Text = i < step ? "" : i.ToString(),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Foreground = i <= step ? Brushes.White : Brushes.Gray, FontWeight = FontWeights.Bold, FontSize = 14
            };
            if (i > 1) pnlSteps.Children.Add(new Rectangle { Width = 40, Height = 2, Fill = Brushes.LightGray, Margin = new Thickness(4, 0) });
            pnlSteps.Children.Add(circle);
        }

        if (step == 1)
        {
            pnlContent.Children.Add(new TextBlock { Text = "Step 1: Personal Info", Style = (Style)FindResource("SectionHeaderStyle") });
            pnlContent.Children.Add(new TextBlock { Text = "Name", Style = (Style)FindResource("LabelStyle") });
            var txtName = new TextBox { Name = "txtWizardName", MinWidth = 300, Margin = new Thickness(0, 0, 0, 8) };
            pnlContent.Children.Add(txtName);

            pnlContent.Children.Add(new TextBlock { Text = "Date of Birth", Style = (Style)FindResource("LabelStyle") });
            DatePicker dpDOB = new DatePicker { Name = "dpWizardDOB", MinWidth = 200, Margin = new Thickness(0, 0, 0, 8) };
            pnlContent.Children.Add(dpDOB);

            pnlContent.Children.Add(new TextBlock { Text = "Gender", Style = (Style)FindResource("LabelStyle") });
            var genderCombo = new ComboBox { Name = "cmbWizardGender", MinWidth = 200 };
            genderCombo.Items.Add("Male");
            genderCombo.Items.Add("Female");
            genderCombo.Items.Add("Other");
            pnlContent.Children.Add(genderCombo);
        }
        else if (step == 2)
        {
            pnlContent.Children.Add(new TextBlock { Text = "Step 2: Address", Style = (Style)FindResource("SectionHeaderStyle") });
            pnlContent.Children.Add(new TextBlock { Text = "Street", Style = (Style)FindResource("LabelStyle") });
            TextBox txtStreet = new TextBox { Name = "txtWizardStreet", MinWidth = 400, Margin = new Thickness(0, 0, 0, 8) };
            pnlContent.Children.Add(txtStreet);

            pnlContent.Children.Add(new TextBlock { Text = "City", Style = (Style)FindResource("LabelStyle") });
            TextBox txtCity = new TextBox { Name = "txtWizardCity", MinWidth = 200, Margin = new Thickness(0, 0, 0, 8) };
            pnlContent.Children.Add(txtCity);

            pnlContent.Children.Add(new TextBlock { Text = "Country", Style = (Style)FindResource("LabelStyle") });
            ComboBox cmbCountry = new ComboBox { Name = "cmbWizardCountry", MinWidth = 200 };
            cmbCountry.Items.Add("China");
            cmbCountry.Items.Add("United States");
            cmbCountry.Items.Add("Japan");
            cmbCountry.Items.Add("Other");
            pnlContent.Children.Add(cmbCountry);
        }
        else if (step == 3)
        {
            pnlContent.Children.Add(new TextBlock { Text = "Step 3: Review & Confirm", Style = (Style)FindResource("SectionHeaderStyle") });

            var reviewPanel = new StackPanel { Background = Brushes.LightGray, Padding = new Thickness(16), CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 0, 16) };
            reviewPanel.Children.Add(new TextBlock { Text = "Review your information below:", Margin = new Thickness(0, 0, 0, 12) });
            var txtSummary = new TextBlock
            {
                Text = "Your form data will be summarized here before final submission.",
                Foreground = Brushes.DimGray, FontSize = 13
            };
            reviewPanel.Children.Add(txtSummary);
            pnlContent.Children.Add(reviewPanel);
        }

        // Buttons
        if (step > 1)
        {
            var btnPrev = new Button
            {
                Content = "Previous", Padding = new Thickness(16, 6),
                Margin = new Thickness(0, 0, 12, 0), Style = (Style)FindResource("PrimaryButtonStyle")
            };
            int prevStep = step - 1;
            btnPrev.Click += (s, e) => RenderWizardStep(panel, pnlSteps, pnlContent, pnlButtons, prevStep);
            pnlButtons.Children.Add(btnPrev);
        }

        if (step < 3)
        {
            int nextStep = step + 1;
            var btnNext = new Button { Content = "Next", Style = (Style)FindResource("PrimaryButtonStyle"), MinWidth = 80 };
            btnNext.Click += (s, e) => RenderWizardStep(panel, pnlSteps, pnlContent, pnlButtons, nextStep);
            pnlButtons.Children.Add(btnNext);
        }
        else
        {
            var btnSubmit = new Button { Content = "Submit", Style = (Style)FindResource("PrimaryButtonStyle"), MinWidth = 100 };
            btnSubmit.Click += (s, e) => MessageBox.Show("Form submitted successfully!", "Done", MessageBoxButton.OK, MessageBoxImage.Success);
            pnlButtons.Children.Add(btnSubmit);

            var btnReset = new Button { Content = "Reset", Padding = new Thickness(16, 6), Margin = new Thickness(16, 0, 0, 0) };
            btnReset.Click += (s, e) => RenderWizardStep(panel, pnlSteps, pnlContent, pnlButtons, 1);
            pnlButtons.Children.Add(btnReset);
        }
    }
}

// =============================================
//  Shared ToggleSwitch control (extends CheckBox)
// =============================================

public class ToggleSwitch : CheckBox
{
    static ToggleSwitch()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ToggleSwitch), new FrameworkPropertyMetadata(typeof(ToggleSwitch)));
    }

    protected override void OnClick()
    {
        IsOn = !IsOn;
        base.OnClick();
    }

    public bool IsOn { get; set; }

    protected override AutomationPeer OnCreateAutomationPeer() => new ToggleSwitchPeer(this);

    private class ToggleSwitchPeer : CheckBoxAutomationPeer
    {
        public ToggleSwitchPeer(ToggleSwitch owner) : base(owner) { }
        public override List<AutomationPeer> GetChildrenCore()
        {
            var peer = new SwitchAutomationPeer(this);
            return new List<AutomationPeer> { peer };
        }

        private bool IsToggle => ((ToggleSwitch)Owner).IsOn;
    }

    private class SwitchAutomationPeer : AutomationPeer
    {
        private readonly ToggleSwitch _owner;
        public SwitchAutomationPeer(ToggleSwitch owner) : base(owner) => _owner = owner;
        protected override string GetNameCore() => _owner.Content?.ToString() ?? "Toggle";
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Toggle;
    }
}
