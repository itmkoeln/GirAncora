using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Seite "Erinnerungen": Unwetter, Feiertage und Ferien, Geburtstage, Neustart.</summary>
    internal sealed partial class SettingsForm
    {
        private void FillReminders(TableLayoutPanel t)
        {
            LocalState local = LocalState.Current;
            if (Weather.Allowed)
            {
                Head(t, L.T("Storms"));
                var on = new CheckBox { Text = L.T("StormsOn"), AutoSize = true, Checked = local.StormsOn, Enabled = Storms.Possible };
                Wide(t, on);
                Hint(t, Storms.Possible ? L.T("StormsHint", local.Place.Name) : L.T("StormsNotHere"));
                _apply.Add(() => { if (local.StormsOn == on.Checked) return; local.StormsOn = on.Checked; local.Save(); Storms.Reset(); });
                Combo(t, L.T("StormLevel"), Result.StormLevel, v => Result.StormLevel = (int)v, new[] { 1, 2, 3, 4 }.Select(i => new Choice { Value = i, Text = i + "  " + Storms.LevelName(i) }).ToArray());
                if (Features.On(Features.Focus)) Check(t, L.T("QuietStorm"), Result.QuietStorm, v => Result.QuietStorm = v);
            }
            if (Agenda.Allowed)
            {
                Head(t, L.T("Holidays"));
                Combo(t, L.T("HolidayState"), Result.HolidayState ?? "", v => Result.HolidayState = (string)v, new[] { new Choice { Value = "", Text = L.T("HolidayNone") } }.Concat(Holidays.States.Select(s => new Choice { Value = s, Text = Holidays.NameOf(s) })).ToArray());
                Check(t, L.T("SchoolBreaks"), Result.SchoolBreaks, v => Result.SchoolBreaks = v);
                Hint(t, L.T("SchoolBreaksHint"));
                Head(t, L.T("Birthdays"));
                var list = new Button { Text = L.T("BirthdaysEdit"), AutoSize = true, MinimumSize = new Size(190, 28) };
                list.Click += (s, e) => BirthdaysForm.Open();
                Row(t, L.T("Birthdays"), list);
                Check(t, L.T("BirthdayNotice"), Result.BirthdayNotice, v => Result.BirthdayNotice = v);
                Number(t, L.T("BirthdayAhead"), Result.BirthdayAhead, 0, 30, v => Result.BirthdayAhead = v);
            }
            Head(t, "Windows");
            Check(t, L.T("RestartNotice"), Result.RestartNotice, v => Result.RestartNotice = v);
        }
    }
}
