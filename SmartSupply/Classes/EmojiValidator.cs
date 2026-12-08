using System;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace SmartSupply
{
    public static class EmojiValidator
    {
        private static bool IsEmojiCodePoint(int codePoint)
        {
            return (codePoint >= 0x1F000 && codePoint <= 0x1FAFF) || 
                   (codePoint >= 0x2600 && codePoint <= 0x27BF) ||   
                   (codePoint >= 0x2300 && codePoint <= 0x23FF) ||   
                   (codePoint >= 0x2B00 && codePoint <= 0x2BFF) ||   
                   (codePoint >= 0xE0000 && codePoint <= 0xE007F) || 
                   (codePoint == 0x200D) ||                          
                   (codePoint == 0xFE0F) ||                         
                   (codePoint == 0x20E3);                            
        }

        private static bool HasEmoji(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                int codePoint;

                if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]))
                {
                    codePoint = char.ConvertToUtf32(c, s[i + 1]);
                    i++; 
                }
                else if (char.IsSurrogate(c))
                {
                    return true;
                }
                else
                {
                    codePoint = c;
                }

                if (IsEmojiCodePoint(codePoint))
                    return true;
            }
            return false;
        }

        private static bool IsEmoji(char c)
        {
            if (char.IsSurrogate(c))
                return true;
            return IsEmojiCodePoint(c);
        }

        public static string RemoveEmoji(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            StringBuilder result = new StringBuilder();
            StringInfo stringInfo = new StringInfo(text);

            for (int i = 0; i < stringInfo.LengthInTextElements; i++)
            {
                string element = stringInfo.SubstringByTextElements(i, 1);
                if (!HasEmoji(element))
                {
                    result.Append(element);
                }
            }

            return result.ToString();
        }

        public static void AttachValidation(Control input, bool showWarning = true)
        {
            if (input == null)
                return;

            input.KeyPress -= Input_KeyPress;
            input.TextChanged -= Input_TextChanged;

            input.Tag = showWarning;

            input.KeyPress += Input_KeyPress;
            input.TextChanged += Input_TextChanged;
        }

        private static void Input_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (IsEmoji(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private static void Input_TextChanged(object sender, EventArgs e)
        {
            Control input = sender as Control;
            if (input == null)
                return;

            string originalText = input.Text;
            string cleanedText = RemoveEmoji(originalText);

            if (originalText != cleanedText)
            {
                TextBox textBox = input as TextBox;
                int cursorPosition = textBox != null ? textBox.SelectionStart : cleanedText.Length;

                input.TextChanged -= Input_TextChanged;
                input.Text = cleanedText;
                input.TextChanged += Input_TextChanged;

                if (textBox != null)
                    textBox.SelectionStart = Math.Min(cursorPosition, cleanedText.Length);

                bool showWarning = input.Tag is bool && (bool)input.Tag;
                if (showWarning)
                {
                    MessageBox.Show(
                        "Emojis and special characters are not allowed in this field.",
                        "Invalid Input",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
        }
    }
}
