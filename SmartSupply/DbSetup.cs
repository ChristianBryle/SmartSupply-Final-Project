using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartSupply
{
    /// <summary>
    /// Updates an existing database so Transactions_log accepts every movement type
    /// used by the app (Stock In, Stock Out, Quotation). Safe to run every startup.
    /// </summary>
    internal static class DbSetup
    {
        public static readonly string[] MovementTypes = { "Stock In", "Stock Out", "Quotation" };

        private const string UpgradeSql = @"
DECLARE @name sysname, @def nvarchar(max);

SELECT TOP 1 @name = cc.name, @def = cc.definition
FROM sys.check_constraints cc
WHERE cc.parent_object_id = OBJECT_ID('dbo.Transactions_log')
  AND cc.definition LIKE '%transaction_type%';

-- Drop the old constraint if it does not allow 'Quotation' yet
-- (or if the column still needs widening, since the column can't change while the constraint exists).
IF @name IS NOT NULL AND (@def NOT LIKE '%Quotation%' OR COL_LENGTH('dbo.Transactions_log', 'transaction_type') < 20)
BEGIN
    EXEC('ALTER TABLE dbo.Transactions_log DROP CONSTRAINT ' + QUOTENAME(@name));
    SET @name = NULL;
END

IF COL_LENGTH('dbo.Transactions_log', 'transaction_type') < 20
    EXEC('ALTER TABLE dbo.Transactions_log ALTER COLUMN transaction_type VARCHAR(20) NOT NULL');

IF @name IS NULL
    EXEC('ALTER TABLE dbo.Transactions_log ADD CONSTRAINT CK_translog_type
          CHECK (transaction_type IN (''Stock In'', ''Stock Out'', ''Quotation''))');
";

        public static void EnsureSchema()
        {
            try
            {
                DBconnection.Execute(UpgradeSql);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Could not update the Transactions_log table to support quotations.\n" +
                    "Please run the latest SQLDB\\Query.sql changes manually.\n\n" + ex.Message,
                    "SmartSupply", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
