using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SharpOcarina
{
    public partial class FlagLog : Form
    {
        private readonly MainForm mainform;
        private readonly List<Tuple<ZScene.ZRoom, ZActor>> actorLinks = new List<Tuple<ZScene.ZRoom, ZActor>>();
        private readonly ActorTextLinks textLinks;
        private ZScene scene;

        public FlagLog(MainForm mainform)
        {
            InitializeComponent();
            this.mainform = mainform;
            textLinks = new ActorTextLinks(TextBox, FocusActorLink);
            ReloadLog();
        }

        private void ReloadLog()
        {
            scene = MainForm.CurrentScene;
            actorLinks.Clear();
            if (scene == null)
                textLinks.Clear();
            else
                textLinks.SetRtf(mainform.GenerateFlagLog(actorLinks));
        }

        private void FocusActorLink(int index)
        {
            if (index >= actorLinks.Count)
                return;

            var target = actorLinks[index];
            if (scene != MainForm.CurrentScene || !mainform.SelectAndFocusActor(target.Item1, target.Item2))
                ReloadLog();
        }

        private void Ok_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void Refresh_Click(object sender, EventArgs e)
        {
            ReloadLog();
        }

        private void FlagLog_FormClosed(object sender, FormClosedEventArgs e)
        {
            MainForm.flaglog_visible = false;
        }
    }

    internal sealed class ActorTextLinks
    {
        private readonly RichTextBox textBox;
        private readonly Action<int> activateLink;
        private readonly List<Tuple<int, int, int>> linkRanges = new List<Tuple<int, int, int>>();

        public ActorTextLinks(RichTextBox textBox, Action<int> activateLink)
        {
            this.textBox = textBox;
            this.activateLink = activateLink;
            textBox.ReadOnly = true;
            textBox.DetectUrls = false;
            textBox.MouseMove += ActorLinkMouseMove;
            textBox.MouseLeave += (sender, e) => textBox.Cursor = Cursors.IBeam;
            textBox.MouseClick += ActorLinkClicked;
        }

        public void Clear()
        {
            linkRanges.Clear();
            textBox.Clear();
        }

        public void SetRtf(string rtf)
        {
            linkRanges.Clear();
            textBox.Rtf = rtf;
            textBox.ReadOnly = false;
            int removed = 0;
            foreach (Match match in Regex.Matches(textBox.Text, @"\[\[actor:([0-9]+)\]\](.*?)\[\[/actor\]\]"))
            {
                Group label = match.Groups[2];
                int start = match.Index - removed;
                int prefixLength = label.Index - match.Index;
                int suffixLength = match.Length - prefixLength - label.Length;

                textBox.Select(start + prefixLength + label.Length, suffixLength);
                textBox.SelectedText = "";
                textBox.Select(start, prefixLength);
                textBox.SelectedText = "";

                linkRanges.Add(Tuple.Create(start, start + label.Length, int.Parse(match.Groups[1].Value)));
                removed += prefixLength + suffixLength;
            }

            textBox.ReadOnly = true;
            textBox.Select(0, 0);
            textBox.ScrollToCaret();
        }

        private int GetActorLinkAt(Point location)
        {
            int character = textBox.GetCharIndexFromPosition(location);

            foreach (var range in linkRanges)
            {
                if (character < range.Item1)
                    break;
                if (character > range.Item2)
                    continue;

                // rich edit can return the caret position on either side of the glyph under the mouse
                if ((character < range.Item2 && IsOverCharacter(character, location)) ||
                    (character > range.Item1 && IsOverCharacter(character - 1, location)))
                    return range.Item3;
            }

            return -1;
        }

        private bool IsOverCharacter(int character, Point location)
        {
            Point start = textBox.GetPositionFromCharIndex(character);
            if (location.X < start.X || location.Y < start.Y || location.Y >= start.Y + textBox.Font.Height)
                return false;

            Point end = textBox.GetPositionFromCharIndex(character + 1);
            int right = end.X;
            if (end.Y != start.Y)
            {
                string glyph = textBox.Text.Substring(character, 1);
                right = start.X + TextRenderer.MeasureText(glyph, textBox.Font, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            }

            return location.X < right;
        }

        private void ActorLinkMouseMove(object sender, MouseEventArgs e)
        {
            textBox.Cursor = GetActorLinkAt(e.Location) >= 0 ? Cursors.Hand : Cursors.IBeam;
        }

        private void ActorLinkClicked(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            int index = GetActorLinkAt(e.Location);
            if (index < 0)
                return;

            activateLink(index);
        }
    }
}
