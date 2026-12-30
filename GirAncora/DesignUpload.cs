using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>
    /// Ein eigenes Design auf der Webseite vorschlagen. Es geht genau das hinaus, was im Fenster steht: Name, Farben und Formen, ein kleines Bild des leeren Docks
    /// und, wenn angegeben, der Name des Gestalters. Erscheinen darf es erst, wenn jemand es dort freigibt.
    /// </summary>
    internal sealed class DesignUploadForm : Form
    {
        public new const string Site = "https://girancora.itm.ovh";
        private readonly OwnDesign _design;
        private readonly Bitmap _picture;
        private readonly TextBox _by = new TextBox { Width = 240, MaxLength = 40 };
        private readonly Toggle _mine = new Toggle { Text = L.T("UploadMine"), AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
        private readonly Label _state = new Label { AutoSize = true, MaximumSize = new Size(420, 0), Margin = new Padding(3, 6, 3, 3) };
        private readonly Button _send;

        public DesignUploadForm(OwnDesign design)
        {
            _design = design;
            _picture = DesignTile.Draw(design.Value, 320);
            Dialogs.Setup(this, L.T("UploadTitle"));
            StartPosition = FormStartPosition.CenterParent;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new PictureBox { Image = _picture, SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(160, 160), AccessibleName = design.Name });
            t.Controls.Add(Dialogs.Heading(design.Name));
            t.Controls.Add(new Label { Text = L.T("UploadHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(420, 0), Margin = new Padding(3, 2, 3, 8) });
            t.Controls.Add(Dialogs.Caption(L.T("UploadBy")));
            _by.AccessibleName = L.T("UploadBy");
            _by.Text = ToolBox.Read("DesignBy") ?? "";
            t.Controls.Add(_by);
            t.Controls.Add(_mine);
            t.Controls.Add(_state);
            var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, WrapContents = false };
            var close = new Button { Text = L.T("Close"), AutoSize = true, MinimumSize = new Size(90, 30), DialogResult = DialogResult.Cancel };
            _send = new Button { Text = L.T("UploadSend"), AutoSize = true, MinimumSize = new Size(90, 30), Enabled = false };
            _send.Click += async (s, e) => await Send();
            _mine.CheckedChanged += (s, e) => _send.Enabled = _mine.Checked;
            row.Controls.Add(close); row.Controls.Add(_send);
            t.Controls.Add(row);
            Controls.Add(t);
            CancelButton = close;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }

        private async Task Send()
        {
            _send.Enabled = _mine.Enabled = _by.Enabled = false;
            _state.Text = L.T("UploadSending");
            string by = _by.Text.Trim();
            ToolBox.Write("DesignBy", by.Length == 0 ? null : by);
            bool ok = false;
            string why = L.T("UploadOffline");
            try
            {
                string body;
                using (var png = new MemoryStream()) { _picture.Save(png, ImageFormat.Png); body = JsonSerializer.Serialize(new { design = OwnDesigns.Text(_design), picture = Convert.ToBase64String(png.ToArray()), by }); }
                using (HttpClient http = DisplayTools.Client(20)) using (var content = new StringContent(body, Encoding.UTF8, "application/json")) using (HttpResponseMessage answer = await http.PostAsync(Site + "/api/designs", content))
                {
                    ok = (int)answer.StatusCode == 202; // nur die eigene Webseite antwortet so
                    if ((int)answer.StatusCode == 429) why = L.T("UploadTooMany"); else if ((int)answer.StatusCode == 409) why = L.T("UploadTwice");
                }
            }
            catch (Exception ex) when (DisplayTools.Offline(ex)) { }
            if (IsDisposed) return;
            _state.Text = ok ? L.T("UploadDone") : why;
            _by.Enabled = _mine.Enabled = _send.Enabled = !ok;
        }

        protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) _picture.Dispose(); }
    }
}
