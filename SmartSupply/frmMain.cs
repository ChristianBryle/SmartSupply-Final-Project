using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace SmartSupply
{
    public partial class frmMain : Form
    {
        private readonly int currentUserId;
        private DataTable _markupProducts;
        private DataTable _marginProducts;
        private bool _loadingProducts;
        private bool _updatingCalculatorFields;

        private readonly PriceCalculator _markupCalc = new PriceCalculator(new MarkupStrategy());
        private readonly PriceCalculator _marginCalc = new PriceCalculator(new MarginStrategy());

        private readonly Cart cart = new Cart();

        private readonly SalesFacade sales = new SalesFacade();

        public frmMain(int userId)
        {
            InitializeComponent();
            currentUserId = userId;
            textBox1.MaxLength = 100;

            try
            {
                InitializePriceCalculator();
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex, "Price Calculator");
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            foreach (DataGridView grid in new[] { dataGridView1, dataGridView2, dataGridView3, dataGridView4, dataGridView5, dataGridView6, dataGridView7 })
            {
                grid.ReadOnly = true;
                grid.AllowUserToAddRows = false;
                grid.AllowUserToDeleteRows = false;
                grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                grid.MultiSelect = false;
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            }

            button2.Click += btnDeleteCategory_Click;
            button3.Click += btnEditCategory_Click;
            button7.Click += btnDeleteProduct_Click;
            button9.Click += btnSearchProduct_Click;
            textBox2.KeyDown += (s, args) => { if (args.KeyCode == Keys.Enter) SearchProducts(); };
            button14.Click += btnAddToCart_Click;
            button11.Click += btnClearCart_Click;
            button12.Click += btnRemoveFromCart_Click;
            button1.Click += btnViewQuotation_Click;
            btnDelete.Click += btnDeleteQuotation_Click;
            button13.Click += btnCompleteSale_Click;
            btnSavedQuotation.Click += btnSavedQuotation_Click;
            textBox3.TextChanged += (s, args) => UpdateChange();

            EmojiValidator.AttachValidation(textBox1, showWarning: true);
            EmojiValidator.AttachValidation(textBox2, showWarning: true);
            EmojiValidator.AttachValidation(numericUpDown1, showWarning: true);
            EmojiValidator.AttachValidation(textBox3, showWarning: true);

            InitCart();
            InitMovementTypeFilter();
            RefreshAll();

            InventoryEvents.Changed += OnInventoryChanged;
            FormClosed += (s, args) => InventoryEvents.Changed -= OnInventoryChanged;
        }

        private void OnInventoryChanged(object sender, InventoryChangedEventArgs e)
        {
            try
            {
                switch (e.Change)
                {
                    case InventoryChange.Products:
                    case InventoryChange.Categories:
                        RefreshAll();
                        RefreshPriceProducts();
                        break;
                    case InventoryChange.Stock:
                    case InventoryChange.Sale:
                        RefreshAll();
                        break;
                    case InventoryChange.Quotations:
                        LoadQuotations();
                        LoadMovements();
                        break;
                }
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private bool _loadingMovementTypes;

        private void InitMovementTypeFilter()
        {
            _loadingMovementTypes = true;
            try
            {
                comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
                comboBox1.Items.Clear();
                comboBox1.Items.Add("All Types");
                try
                {
                    foreach (DataRow r in DBconnection.Query("SELECT type_name FROM movement_types ORDER BY type_id").Rows)
                        comboBox1.Items.Add(r["type_name"].ToString());
                }
                catch (SqlException ex)
                {
                    ErrorMessages.Show(ex, "load the movement types", "Inventory Movements");
                }
                comboBox1.Items.Add("Quotation");
                comboBox1.SelectedIndex = 0;
            }
            finally
            {
                _loadingMovementTypes = false;
            }

            comboBox1.SelectedIndexChanged += MovementType_Changed;
        }

        private static void ShowDatabaseError(Exception ex, string title = "SmartSupply")
        {
            ErrorMessages.Show(ex, "complete this action", title);
        }

        private void MovementType_Changed(object sender, EventArgs e)
        {
            if (_loadingMovementTypes)
                return;
            try
            {
                LoadMovements();
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void InitializePriceCalculator()
        {
            ConfigureNumeric(nudQuantityMarkUp, 0);
            ConfigureNumeric(nudQuantityMargin, 0);
            ConfigureNumeric(nudTotalCostMarkUp, 2);
            ConfigureNumeric(nudTotalCostMargin, 2);
            ConfigurePercentTextBox(cboMarkUpPercent);
            ConfigurePercentTextBox(textBox4);
            ConfigurePriceTextBox(lblSellingPrice);
            ConfigurePriceTextBox(lblSuggestedPrice);

            cboProductMarkUp.SelectedIndexChanged += MarkupInput_Changed;
            cboProductMarkUp.TextChanged += MarkupInput_Changed;
            nudTotalCostMarkUp.ValueChanged += MarkupInput_Changed;
            nudQuantityMarkUp.ValueChanged += MarkupInput_Changed;
            cboMarkUpPercent.TextChanged += MarkupInput_Changed;
            lblSellingPrice.TextChanged += MarkupPrice_Changed;

            cboProductMargin.SelectedIndexChanged += MarginInput_Changed;
            cboProductMargin.TextChanged += MarginInput_Changed;
            nudTotalCostMargin.ValueChanged += MarginInput_Changed;
            nudQuantityMargin.ValueChanged += MarginInput_Changed;
            textBox4.TextChanged += MarginInput_Changed;
            lblSuggestedPrice.TextChanged += MarginPrice_Changed;

            btnCalculateMarkUp.Click += btnCalculateMarkUp_Click;
            smartmarginbutton.Click += btnCalculateMargin_Click;
            btnApplyMarkUpPrice.Click += btnApplyMarkUpPrice_Click;

            LoadPriceProducts();
            ResetMarkupResults();
            ResetMarginResults();
        }

        private void MarkupInput_Changed(object sender, EventArgs e)
        {
            if (_loadingProducts || _updatingCalculatorFields) return;
            ResetMarkupResults();
        }

        private void MarginInput_Changed(object sender, EventArgs e)
        {
            if (_loadingProducts || _updatingCalculatorFields) return;
            ResetMarginResults();
        }

        private void MarkupPrice_Changed(object sender, EventArgs e)
        {
            if (_loadingProducts || _updatingCalculatorFields) return;
            _markupCalc.PriceWasLastEdited = true;
            lblUnitCostMarkUp.Text = Money.Peso(0m);
            lblProfitMarkUp.Text = Money.Peso(0m);
        }

        private void MarginPrice_Changed(object sender, EventArgs e)
        {
            if (_loadingProducts || _updatingCalculatorFields) return;
            _marginCalc.PriceWasLastEdited = true;
            lblUnitCostMargin.Text = Money.Peso(0m);
            lblProfitMargin.Text = Money.Peso(0m);
        }

        private static string FormatPercent(decimal percent)
        {
            return percent.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private void btnCalculateMarkUp_Click(object sender, EventArgs e)
        {
            DataRow row = FindProductRow(_markupProducts, cboProductMarkUp.Text);
            if (row == null)
            {
                ShowInputError("Please select a product from the list.");
                return;
            }

            decimal quantity = nudQuantityMarkUp.Value;
            decimal totalCost = nudTotalCostMarkUp.Value;

            if (quantity <= 0)
            {
                ShowInputError("This product has no available stock, so unit cost cannot be computed.");
                return;
            }
            if (totalCost <= 0)
            {
                ShowInputError("Please enter a total cost greater than zero.");
                return;
            }

            decimal unitCost = PriceCalculator.UnitCost(totalCost, quantity);
            decimal sellingPrice;

            if (_markupCalc.PriceWasLastEdited)
            {
                if (!TryGetPrice(lblSellingPrice, out sellingPrice) || sellingPrice <= 0m)
                {
                    ShowInputError("Please enter a valid selling price greater than zero.");
                    RestoreMarkupPrice();
                    InvalidateMarkup();
                    return;
                }

                if (sellingPrice < unitCost && !ConfirmLossSellingPrice(unitCost))
                {
                    InvalidateMarkup();
                    return;
                }

                decimal markup = _markupCalc.PercentFromPrice(unitCost, sellingPrice);
                SetCalculatorText(cboMarkUpPercent, FormatPercent(markup));
            }
            else
            {
                if (string.IsNullOrWhiteSpace(cboMarkUpPercent.Text) || !TryGetPercent(cboMarkUpPercent, out decimal markup))
                {
                    ShowInputError("Markup percentage must be a whole number from 1 to 99.");
                    return;
                }

                sellingPrice = _markupCalc.PriceFromPercent(unitCost, markup);
                SetCalculatorText(lblSellingPrice, Money.Peso(sellingPrice));
            }

            _markupCalc.Accept(sellingPrice);

            lblUnitCostMarkUp.Text = Money.Peso(Math.Round(unitCost, 2, MidpointRounding.AwayFromZero));
            lblProfitMarkUp.Text = Money.Peso(PriceCalculator.Profit(sellingPrice, unitCost));
            _markupCalc.CalculationValid = true;
            btnApplyMarkUpPrice.Enabled = true;
        }

        private void btnCalculateMargin_Click(object sender, EventArgs e)
        {
            DataRow row = FindProductRow(_marginProducts, cboProductMargin.Text);
            if (row == null)
            {
                ShowInputError("Please select a product from the list.");
                return;
            }

            decimal quantity = nudQuantityMargin.Value;
            decimal totalCost = nudTotalCostMargin.Value;

            if (quantity <= 0)
            {
                ShowInputError("Please enter a quantity greater than zero.");
                return;
            }
            if (totalCost <= 0)
            {
                ShowInputError("Please enter a total cost greater than zero.");
                return;
            }

            decimal unitCost = PriceCalculator.UnitCost(totalCost, quantity);
            decimal sellingPrice;

            if (_marginCalc.PriceWasLastEdited)
            {
                if (!TryGetPrice(lblSuggestedPrice, out sellingPrice) || sellingPrice <= unitCost)
                {
                    ShowInputError("The suggested selling price must be greater than the unit cost.");
                    RestoreMarginPrice();
                    return;
                }

                decimal margin = _marginCalc.PercentFromPrice(unitCost, sellingPrice);
                if (margin < 1m || margin > 99m)
                {
                    ShowInputError("The selling price produces a margin percentage outside the allowed range of 1% to 99%.");
                    return;
                }

                SetCalculatorText(textBox4, FormatPercent(margin));
            }
            else
            {
                if (string.IsNullOrWhiteSpace(textBox4.Text) || !TryGetPercent(textBox4, out decimal margin))
                {
                    ShowInputError("Margin percentage must be a whole number from 1 to 99.");
                    return;
                }

                sellingPrice = _marginCalc.PriceFromPercent(unitCost, margin);
                SetCalculatorText(lblSuggestedPrice, Money.Peso(sellingPrice));
            }

            _marginCalc.Accept(sellingPrice);

            lblUnitCostMargin.Text = Money.Peso(Math.Round(unitCost, 2, MidpointRounding.AwayFromZero));
            lblProfitMargin.Text = Money.Peso(PriceCalculator.Profit(sellingPrice, unitCost));
        }

        private void InvalidateMarkup()
        {
            _markupCalc.CalculationValid = false;
            btnApplyMarkUpPrice.Enabled = false;
        }

        private void btnApplyMarkUpPrice_Click(object sender, EventArgs e)
        {
            if (!_markupCalc.CalculationValid)
            {
                ShowInputError("Please complete a valid Mark Up calculation first.");
                return;
            }

            DataRow row = FindProductRow(_markupProducts, cboProductMarkUp.Text);
            if (row == null)
            {
                ShowInputError("Please select a product from the list.");
                return;
            }

            decimal quantity = nudQuantityMarkUp.Value;
            decimal totalCost = nudTotalCostMarkUp.Value;
            if (quantity <= 0 || totalCost <= 0 || !TryGetPrice(lblSellingPrice, out decimal sellingPrice))
            {
                ShowInputError("Please complete a valid Mark Up calculation first.");
                return;
            }

            decimal unitCost = PriceCalculator.UnitCost(totalCost, quantity);
            if (sellingPrice <= unitCost)
            {
                ShowInvalidSellingPrice(unitCost);
                InvalidateMarkup();
                return;
            }

            string productName = Convert.ToString(row["product_name"]);
            if (MessageBox.Show(
                    "Set the selling price of " + productName + " to " + Money.Peso(sellingPrice) + "?",
                    "Price Calculator", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            int productId = Convert.ToInt32(row["product_id"]);
            if (!SaveMarkUpSellingPrice(productId, sellingPrice))
                return;

            InventoryEvents.Publish(InventoryChange.Products);
            MessageBox.Show("Product selling price has been successfully updated!", "Price Calculator",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void RefreshPriceProducts()
        {
            DataRow markupRow = FindProductRow(_markupProducts, cboProductMarkUp.Text);
            DataRow marginRow = FindProductRow(_marginProducts, cboProductMargin.Text);
            object markupId = markupRow != null ? markupRow["product_id"] : null;
            object marginId = marginRow != null ? marginRow["product_id"] : null;

            LoadPriceProducts();

            _loadingProducts = true;
            try
            {
                if (markupId != null)
                {
                    cboProductMarkUp.SelectedValue = markupId;
                }
                if (marginId != null)
                {
                    cboProductMargin.SelectedValue = marginId;
                }
            }
            finally
            {
                _loadingProducts = false;
            }
        }

        private void LoadPriceProducts()
        {
            _loadingProducts = true;

            try
            {
                _markupProducts = GetProductsTable();
                _marginProducts = GetProductsTable();

                BindCombo(cboProductMarkUp, _markupProducts);
                BindCombo(cboProductMargin, _marginProducts);
            }
            finally
            {
                _loadingProducts = false;
            }
        }

        private void BindCombo(ComboBox cbo, DataTable table)
        {
            cbo.DataSource = null;
            cbo.DisplayMember = "product_name";
            cbo.ValueMember = "product_id";
            cbo.DataSource = table;
            cbo.SelectedIndex = -1;

            ConfigureSearchCombo(cbo);
        }

        private static void ConfigureSearchCombo(ComboBox combo)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDown;
            combo.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            combo.AutoCompleteSource = AutoCompleteSource.ListItems;
        }

        private static void ConfigurePercentTextBox(TextBox textBox)
        {
            textBox.Text = string.Empty;
            textBox.KeyPress -= PercentTextBox_KeyPress;
            textBox.KeyPress += PercentTextBox_KeyPress;
        }

        private static void ConfigurePriceTextBox(TextBox textBox)
        {
            textBox.KeyPress -= PriceTextBox_KeyPress;
            textBox.KeyPress += PriceTextBox_KeyPress;
            textBox.Enter -= PriceTextBox_Enter;
            textBox.Enter += PriceTextBox_Enter;
            textBox.Leave -= PriceTextBox_Leave;
            textBox.Leave += PriceTextBox_Leave;
        }

        private static void PriceTextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (char.IsControl(e.KeyChar))
                return;

            if (e.KeyChar == '.' && !textBox.Text.Contains("."))
                return;

            if (!char.IsDigit(e.KeyChar))
                e.Handled = true;
        }

        private static void PriceTextBox_Enter(object sender, EventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (TryGetPrice(textBox, out decimal price))
            {
                textBox.Text = price.ToString("0.00", CultureInfo.InvariantCulture);
                textBox.SelectAll();
            }
        }

        private static void PriceTextBox_Leave(object sender, EventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (TryGetPrice(textBox, out decimal price))
                textBox.Text = Money.Peso(price);
        }

        private void SetCalculatorText(TextBox textBox, string value)
        {
            _updatingCalculatorFields = true;
            try
            {
                textBox.Text = value;
            }
            finally
            {
                _updatingCalculatorFields = false;
            }
        }

        private static bool TryGetPrice(TextBox textBox, out decimal price)
        {
            string value = (textBox.Text ?? string.Empty).Replace("₱", string.Empty).Replace(",", string.Empty).Trim();
            return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out price);
        }

        private static void PercentTextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (char.IsControl(e.KeyChar))
                return;

            if (e.KeyChar == '.' && !textBox.Text.Contains("."))
                return;

            if (!char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
                return;
            }

            string value = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength)
                .Insert(textBox.SelectionStart, e.KeyChar.ToString());
            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal percentage) ||
                percentage < 1m || percentage > 99m)
                e.Handled = true;
        }

        private static void ConfigureNumeric(NumericUpDown numeric, int decimalPlaces)
        {
            numeric.Minimum = 0;
            numeric.Maximum = 1000000000;
            numeric.DecimalPlaces = decimalPlaces;
            numeric.ThousandsSeparator = true;
        }

        private static DataRow FindProductRow(DataTable products, string productName)
        {
            if (products == null || string.IsNullOrWhiteSpace(productName))
                return null;

            foreach (DataRow row in products.Rows)
            {
                if (string.Equals(Convert.ToString(row["product_name"]), productName.Trim(), StringComparison.OrdinalIgnoreCase))
                    return row;
            }

            return null;
        }

        private static DataTable GetProductsTable()
        {
            return DBconnection.Query(
                "SELECT product_id, product_name, quantity, unit_price FROM products WHERE is_active = 1 ORDER BY product_name");
        }

        private static bool TryGetPercent(TextBox textBox, out decimal percent)
        {
            percent = 0m;
            string value = (textBox.Text ?? string.Empty).Trim();
            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal numericValue) ||
                numericValue < 1m || numericValue > 99m)
                return false;

            percent = numericValue;
            return true;
        }

        private bool SaveMarkUpSellingPrice(int productId, decimal sellingPrice)
        {
            try
            {
                int affectedRows = DBconnection.Execute(
                    "UPDATE products SET unit_price = @price WHERE product_id = @id",
                    new SqlParameter("@price", sellingPrice),
                    new SqlParameter("@id", productId));
                if (affectedRows != 1)
                {
                    MessageBox.Show("The product selling price was not saved.",
                        "Price Calculator", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
                return true;
            }
            catch (SqlException ex)
            {
                ErrorMessages.Show(ex, "update the product price", "Price Calculator");
                return false;
            }
        }

        private void ResetMarkupResults()
        {
            _markupCalc.Reset();
            btnApplyMarkUpPrice.Enabled = false;
            SetCalculatorText(lblSellingPrice, Money.Peso(0m));
            lblUnitCostMarkUp.Text = Money.Peso(0m);
            lblProfitMarkUp.Text = Money.Peso(0m);
            lblMarkUpUsed.Text = string.Empty;
        }

        private void ResetMarginResults()
        {
            _marginCalc.Reset();
            SetCalculatorText(lblSuggestedPrice, Money.Peso(0m));
            lblUnitCostMargin.Text = Money.Peso(0m);
            lblProfitMargin.Text = Money.Peso(0m);
            lblMarginUsed.Text = string.Empty;
        }

        private void RestoreMarkupPrice()
        {
            decimal? price = _markupCalc.PriceToRestore;
            if (price.HasValue)
                SetCalculatorText(lblSellingPrice, Money.Peso(price.Value));
        }

        private void RestoreMarginPrice()
        {
            decimal? price = _marginCalc.PriceToRestore;
            if (price.HasValue)
                SetCalculatorText(lblSuggestedPrice, Money.Peso(price.Value));
        }

        private void ShowInvalidSellingPrice(decimal unitCost)
        {
            MessageBox.Show(
                "Invalid Selling Price! The selling price cannot be lower than the unit cost because this would result in a loss. Please enter a price higher than " + Money.Peso(unitCost) + ".",
                "Price Calculator", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private bool ConfirmLossSellingPrice(decimal unitCost)
        {
            return MessageBox.Show(
                "The selling price is lower than the unit cost and would result in a loss. Do you want to continue?",
                "Price Calculator", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
        }

        private static void ShowInputError(string message)
        {
            MessageBox.Show(message, "Price Calculator", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void InitCart()
        {
            dataGridView4.DataSource = cart.Table;

            cart.Changed += OnCartChanged;
            dataGridView4.Columns["ID"].Visible = false;
            dataGridView4.Columns["Price"].DefaultCellStyle.Format = "N2";

            numericUpDown1.Minimum = 1;
            numericUpDown1.Maximum = 100000;
            numericUpDown1.Value = 1;
        }

        private void RefreshAll()
        {
            try
            {
                LoadProducts();
                LoadPosProducts();
                LoadCategories();
                LoadMovements();
                LoadDashboard();
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private static int? SelectedId(DataGridView grid, string column)
        {
            if (grid.CurrentRow == null || grid.CurrentRow.Cells[column].Value == null)
                return null;
            return Convert.ToInt32(grid.CurrentRow.Cells[column].Value);
        }

        private void LoadPosProducts()
        {
            dataGridView5.DataSource = DBconnection.Query(
                "SELECT product_id AS [ID], product_name AS [Product], quantity AS [Stock], unit_price AS [Price] " +
                "FROM products WHERE is_active = 1 AND quantity > 0 ORDER BY product_name");
            dataGridView5.Columns["ID"].Visible = false;
            dataGridView5.Columns["Price"].DefaultCellStyle.Format = "N2";
        }

        private void LoadProducts()
        {
            dataGridView3.DataSource = DBconnection.Query(
                "SELECT p.product_id AS [ID], p.product_name AS [Product], c.category_name AS [Category], " +
                "p.quantity AS [Stock], p.reorder_level AS [Reorder Level], p.unit_price AS [Price] " +
                "FROM products p LEFT JOIN categories c ON c.category_id = p.category_id " +
                "WHERE p.is_active = 1 AND (p.product_name LIKE @search OR c.category_name LIKE @search) ORDER BY p.product_name",
                new SqlParameter("@search", "%" + textBox2.Text.Trim() + "%"));
        }

        private void LoadCategories()
        {
            dataGridView2.DataSource = DBconnection.Query(
                "SELECT c.category_id AS [ID], c.category_name AS [Category], " +
                "(SELECT COUNT(*) FROM products p WHERE p.category_id = c.category_id AND p.is_active = 1) AS [Products] " +
                "FROM categories c ORDER BY c.category_name");
        }

        private void LoadMovements()
        {
            string type = comboBox1.SelectedIndex > 0 ? comboBox1.SelectedItem as string : null;

            dataGridView1.DataSource = DBconnection.Query(
                "SELECT log_date AS [Date], product_name AS [Product], log_type AS [Type], direction AS [Direction], " +
                "quantity AS [Quantity], remarks AS [Remarks], recorded_by AS [Recorded By] " +
                "FROM transaction_log " +
                "WHERE (@type IS NULL OR log_type = @type) " +
                "ORDER BY log_date ASC",
                new SqlParameter("@type", SqlDbType.VarChar, 30) { Value = (object)type ?? DBNull.Value });

            if (dataGridView1.Columns.Contains("Date"))
                dataGridView1.Columns["Date"].DefaultCellStyle.Format = "MM/dd/yyyy hh:mm tt";
        }

        private void LoadDashboard()
        {
            label47.Text = Convert.ToInt32(DBconnection.Scalar("SELECT COUNT(*) FROM products WHERE is_active = 1")).ToString();
            label50.Text = Convert.ToInt32(DBconnection.Scalar("SELECT COUNT(*) FROM products WHERE is_active = 1 AND quantity <= reorder_level")).ToString();
            label54.Text = Convert.ToInt32(DBconnection.Scalar("SELECT COUNT(*) FROM sales")).ToString();

            dataGridView6.DataSource = DBconnection.Query(
                "SELECT p.product_name AS [Product], c.category_name AS [Category], " +
                "p.quantity AS [Stock], p.reorder_level AS [Reorder Level] " +
                "FROM products p LEFT JOIN categories c ON c.category_id = p.category_id " +
                "WHERE p.is_active = 1 AND p.quantity <= p.reorder_level ORDER BY p.quantity, p.product_name");
        }

        private void LoadQuotations()
        {
            dataGridView7.DataSource = DBconnection.Query(
                "SELECT q.quotation_id AS [ID], q.quotation_number AS [Quotation No.], " +
                "q.quotation_date AS [Date], u.username AS [Created By], " +
                "ISNULL((SELECT SUM(i.quantity * i.unit_price) FROM quotation_items i WHERE i.quotation_id = q.quotation_id), 0) AS [Total] " +
                "FROM quotations q LEFT JOIN admins u ON u.user_id = q.created_by " +
                "ORDER BY q.quotation_id DESC");

            dataGridView7.Columns["ID"].Visible = false;
            dataGridView7.Columns["Total"].DefaultCellStyle.Format = "N2";
            dataGridView7.Columns["Date"].DefaultCellStyle.Format = "d";
        }

        private void btnSearchProduct_Click(object sender, EventArgs e)
        {
            SearchProducts();
        }

        private void SearchProducts()
        {
            try
            {
                LoadProducts();
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex, "Products");
            }
        }

        private void btnAddToCart_Click(object sender, EventArgs e)
        {
            int? id = SelectedId(dataGridView5, "ID");
            if (id == null)
            {
                MessageBox.Show("Please select a product.", "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DataGridViewRow row = dataGridView5.CurrentRow;
            string name = Convert.ToString(row.Cells["Product"].Value);
            int stock = Convert.ToInt32(row.Cells["Stock"].Value);
            decimal price = Convert.ToDecimal(row.Cells["Price"].Value);
            int qty = (int)numericUpDown1.Value;

            int inCart = cart.QuantityOf(id.Value);

            if (inCart + qty > stock)
            {
                MessageBox.Show($"Not enough stock for {name}.\nAvailable: {stock}, already in cart: {inCart}.", "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            cart.Add(id.Value, name, qty, price);
            numericUpDown1.Value = 1;
        }

        private void OnCartChanged(object sender, EventArgs e)
        {
            label37.Text = Money.Peso(cart.Total);
            UpdateChange();
        }

        private void UpdateChange()
        {
            decimal cash;
            decimal change = decimal.TryParse(textBox3.Text.Trim(), out cash) ? cash - cart.Total : 0m;
            label35.Text = Money.Peso(Math.Max(0m, change));
        }

        private void btnRemoveFromCart_Click(object sender, EventArgs e)
        {
            int? id = SelectedId(dataGridView4, "ID");
            if (id == null)
            {
                MessageBox.Show("Please select an item in the cart.", "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            cart.Remove(id.Value);
        }

        private void btnClearCart_Click(object sender, EventArgs e)
        {
            if (cart.IsEmpty)
                return;
            if (MessageBox.Show("Clear all items from the cart?", "POS Terminal", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            cart.Clear();
        }

        private void btnDeleteProduct_Click(object sender, EventArgs e)
        {
            int? id = SelectedId(dataGridView3, "ID");
            if (id == null)
            {
                MessageBox.Show("Please select a product.", "Products", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show("Remove the selected product?\nIt will be hidden from the catalog and POS, but its sales, quotations and movement history are kept.", "Products", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                DBconnection.Execute(
                    "UPDATE products SET is_active = 0 WHERE product_id = @id",
                    new SqlParameter("@id", id.Value));
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex, "Products");
                return;
            }
            InventoryEvents.Publish(InventoryChange.Products);
        }

        private void button3_Click(object sender, EventArgs e)
        {
            string name = textBox1.Text.Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("Please enter a category name.", "Categories", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                object exists = DBconnection.Scalar("SELECT COUNT(*) FROM categories WHERE category_name = @name", new SqlParameter("@name", name));
                if (Convert.ToInt32(exists) > 0)
                {
                    MessageBox.Show("Category already exists.", "Categories", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                DBconnection.Execute("INSERT INTO categories (category_name) VALUES (@name)", new SqlParameter("@name", name));
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex, "Categories");
                return;
            }
            textBox1.Clear();
            InventoryEvents.Publish(InventoryChange.Categories);
        }

        private void btnEditCategory_Click(object sender, EventArgs e)
        {
            int? id = SelectedId(dataGridView2, "ID");
            if (id == null)
            {
                MessageBox.Show("Please select a category.", "Categories", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (EditCategory editCategory = new EditCategory(id.Value))
            {
                if (editCategory.ShowDialog(this) == DialogResult.OK)
                {
                    MessageBox.Show("Category updated successfully.", "Categories", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void btnDeleteCategory_Click(object sender, EventArgs e)
        {
            int? id = SelectedId(dataGridView2, "ID");
            if (id == null)
            {
                MessageBox.Show("Please select a category.", "Categories", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show("Delete the selected category? Products in it will become uncategorized.", "Categories", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                DBconnection.Execute(
                    "UPDATE products SET category_id = NULL WHERE category_id = @id; DELETE FROM categories WHERE category_id = @id;",
                    new SqlParameter("@id", id.Value));
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex, "Categories");
                return;
            }
            InventoryEvents.Publish(InventoryChange.Categories);
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            pnlDashboard.Show();
            pnlDashboard.BringToFront();
            try
            {
                LoadDashboard();
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void btnProduct_Click(object sender, EventArgs e)
        {
            pnlProducts.Show();
            pnlProducts.BringToFront();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnPOS_Click(object sender, EventArgs e)
        {
            pnlPOSTerminal.Show();
            pnlPOSTerminal.BringToFront();
        }

        private void btnCategories_Click(object sender, EventArgs e)
        {
            pnlCategories.Show();
            pnlCategories.BringToFront();
        }

        private void btnInventoryMovements_Click(object sender, EventArgs e)
        {
            pnlInventoryMovements.Show();
            pnlInventoryMovements.BringToFront();
        }

        private void brtnPriceCalculator_Click(object sender, EventArgs e)
        {
            pnlPriceCalculator.Show();
            pnlPriceCalculator.BringToFront();
        }

        private void button10_Click(object sender, EventArgs e)
        {
            OpenDialog(() => new AddProduct(), "Add Product");
        }

        private void button1_Click(object sender, EventArgs e)
        {
            OpenDialog(() => new Stockin(currentUserId), "Stock In");
        }

        private void button8_Click(object sender, EventArgs e)
        {
            int? id = SelectedId(dataGridView3, "ID");
            if (id == null)
            {
                MessageBox.Show("Please select a product.", "Products", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            OpenDialog(() => new EditProduct(id.Value), "Edit Product");
        }

        private void btnStockOut_Click(object sender, EventArgs e)
        {
            OpenDialog(() => new StockOut(currentUserId), "Stock Out");
        }

        private void OpenDialog(Func<Form> create, string title)
        {
            try
            {
                using (Form dialog = create())
                    dialog.ShowDialog(this);
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex, title);
            }
        }

        private void btnQuatation_Click(object sender, EventArgs e)
        {
            pnlQuotation.Show();
            pnlQuotation.BringToFront();
            try
            {
                LoadQuotations();
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void btnViewQuotation_Click(object sender, EventArgs e)
        {
            try
            {
                int? id = SelectedId(dataGridView7, "ID");
                if (id == null)
                {
                    MessageBox.Show("Please select a quotation.", "Quotation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                DataGridViewRow row = dataGridView7.CurrentRow;
                string quotationNo = row.Cells["Quotation No."].Value.ToString();
                string title = quotationNo;

                Qoutation_items form = new Qoutation_items(id.Value, title);
                form.ShowDialog(this);
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void btnDeleteQuotation_Click(object sender, EventArgs e)
        {
            int? id = SelectedId(dataGridView7, "ID");
            if (id == null)
            {
                MessageBox.Show("Please select a quotation.", "Quotation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show("Delete the selected quotation and all its items?", "Quotation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                sales.DeleteQuotation(id.Value);
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void btnCompleteSale_Click(object sender, EventArgs e)
        {
            if (cart.IsEmpty)
            {
                MessageBox.Show("The cart is empty.", "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            decimal total = cart.Total;
            decimal cash;
            if (!decimal.TryParse(textBox3.Text.Trim(), out cash) || cash < total)
            {
                MessageBox.Show("Cash received must be at least " + Money.Peso(total) + ".", "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox3.Focus();
                return;
            }

            SaleResult sale;
            try
            {
                sale = sales.CompleteSale(cart, cash, currentUserId);
            }
            catch (CartChangedException ex)
            {
                ApplyCartChanges(ex, "Sale cancelled.");
                return;
            }
            catch (InsufficientStockException ex)
            {
                MessageBox.Show($"Not enough stock for {ex.ProductName}. Sale cancelled.", "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                RefreshAll();
                return;
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                ShowDatabaseError(ex);
                return;
            }

            if (sale.ReceiptError != null)
            {
                ErrorMessages.Show(sale.ReceiptError, "create the receipt PDF (the sale itself was saved)", "POS Terminal");
            }

            // The receipt PDF is always saved to the receipt folder (App.config "ReceiptFolder")
            // as part of CompleteSale, whichever option the cashier picks below.
            using (RecieptOptions optionsForm = new RecieptOptions(sale.SaleNumber, sale.Change))
            {
                if (optionsForm.ShowDialog(this) == DialogResult.OK)
                {
                    if (optionsForm.ReceiptAction == ReceiptAction.PrintOnly)
                    {
                        bool cancelled;
                        string printer = PrintReceipt(sale, out cancelled);
                        if (cancelled)
                        {
                            string message = "Printing was cancelled.";
                            if (sale.ReceiptPath != null)
                                message += $"\n\nThe receipt was still saved to:\n{sale.ReceiptPath}";
                            MessageBox.Show(message, "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else if (printer != null)
                        {
                            string message = ReceiptPrintBuilder.IsPdfPrinter(printer)
                                ? $"Receipt printed with {printer} and saved to:\n{sale.ReceiptPath}"
                                : $"Receipt sent to printer:\n{printer}";
                            if (!ReceiptPrintBuilder.IsPdfPrinter(printer) && sale.ReceiptPath != null)
                                message += $"\n\nA copy was saved to:\n{sale.ReceiptPath}";
                            MessageBox.Show(message, "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                    else if (sale.ReceiptPath != null)
                    {
                        MessageBox.Show($"Receipt saved to:\n{sale.ReceiptPath}", "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }

            cart.Clear();
            textBox3.Clear();
        }

        private string PrintReceipt(SaleResult sale, out bool cancelled)
        {
            cancelled = false;
            try
            {
                string printer = sales.PrintReceipt(sale, this);
                cancelled = printer == null;
                return printer;
            }
            catch (Exception ex)
            {
                string action = sale.ReceiptPath != null
                    ? "print the receipt (a copy was still saved to " + sale.ReceiptPath + ")"
                    : "print the receipt";
                ErrorMessages.Show(ex, action, "POS Terminal");
                return null;
            }
        }

        private void btnSavedQuotation_Click(object sender, EventArgs e)
        {
            if (cart.IsEmpty)
            {
                MessageBox.Show("The cart is empty.", "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                string quotationNumber = sales.SaveQuotation(cart, currentUserId);

                MessageBox.Show($"Quotation {quotationNumber} saved successfully!", "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Information);
                cart.Clear();
            }
            catch (CartChangedException ex)
            {
                ApplyCartChanges(ex, "The quotation was not saved.");
            }
            catch (SqlException ex)
            {
                ShowDatabaseError(ex, "POS Terminal");
            }
        }

        private void ApplyCartChanges(CartChangedException ex, string outcome)
        {
            var lines = new List<string>();
            foreach (CartChange change in ex.Changes)
            {
                if (change.IsRemoved)
                {
                    cart.Remove(change.ProductId);
                    lines.Add("- " + change.Product + ": no longer available (removed from the cart)");
                }
                else
                {
                    cart.UpdatePrice(change.ProductId, change.NewPrice.Value);
                    lines.Add("- " + change.Product + ": price changed from " + Money.Peso(change.OldPrice) + " to " + Money.Peso(change.NewPrice.Value));
                }
            }

            MessageBox.Show(
                outcome + " Some products changed after they were added to the cart:\n\n" +
                string.Join("\n", lines) +
                "\n\nThe cart has been updated. New total: " + Money.Peso(cart.Total) + ". Please check it and try again.",
                "POS Terminal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RefreshAll();
        }
    }
}