using System;
using System.Globalization;
using System.Linq;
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

        public static bool ContainsEmoji(string text)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            return HasEmoji(text);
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

        public static void AttachValidation(TextBox textBox, bool showWarning = true)
        {
            if (textBox == null)
                return;

            textBox.KeyPress -= TextBox_KeyPress;
            textBox.TextChanged -= TextBox_TextChanged;

            textBox.Tag = showWarning;

            textBox.KeyPress += TextBox_KeyPress;
            textBox.TextChanged += TextBox_TextChanged;
        }

        public static void DetachValidation(TextBox textBox)
        {
            if (textBox == null)
                return;

            textBox.KeyPress -= TextBox_KeyPress;
            textBox.TextChanged -= TextBox_TextChanged;
            textBox.Tag = null;
        }

        private static void TextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (IsEmoji(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private static void TextBox_TextChanged(object sender, EventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox == null)
                return;

            string originalText = textBox.Text;
            string cleanedText = RemoveEmoji(originalText);

            if (originalText != cleanedText)
            {
                int cursorPosition = textBox.SelectionStart;

                textBox.TextChanged -= TextBox_TextChanged;
                textBox.Text = cleanedText;
                textBox.TextChanged += TextBox_TextChanged;

                int newPosition = Math.Min(cursorPosition, cleanedText.Length);
                textBox.SelectionStart = newPosition;

                bool showWarning = textBox.Tag is bool && (bool)textBox.Tag;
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