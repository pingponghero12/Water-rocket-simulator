import runpy
import tempfile
import tkinter as tk
import unittest
from pathlib import Path
from unittest.mock import patch


class SimulatorFormTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        script = Path(__file__).resolve().parents[1] / "simulator.py"
        with patch.object(tk.Tk, "mainloop", tk.Tk.withdraw):
            cls.app = runpy.run_path(str(script))["simulate"].__globals__
        cls.addClassCleanup(cls.app["root"].destroy)

    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.addCleanup(self.directory.cleanup)
        self.project = Path(self.directory.name) / "project.txt"

    def set_entry(self, name, value):
        entry = self.app[name]
        entry.delete(0, tk.END)
        entry.insert(0, str(value))

    def load_project(self):
        with patch("tkinter.filedialog.askopenfilename", return_value=str(self.project)):
            self.app["file_menu"].invoke("Load")

    def test_repeated_pressure_plot(self):
        app = self.app
        app["array_time"][:] = [0, 1]
        app["array_pressure"][:] = [100000, 200000]
        for _ in range(2):
            app["plot_pressure"]()
            self.assertEqual(list(app["ax_left"].lines[0].get_ydata()), [1, 2])
            self.assertEqual(app["array_pressure"], [100000, 200000])

    def test_xenon_specific_gas_constant(self):
        _, specific_constant = self.app["Gas_ReadProperties"]("Xenon", None, None)
        self.assertAlmostEqual(specific_constant, 63.33, places=2)

    def test_cancel_or_invalid_project_preserves_form(self):
        fields = self.app["Project_GetFields"]()
        before = [field.get() for field in fields]
        with patch("tkinter.filedialog.askopenfilename", return_value=""):
            self.app["load_from_file"]()
        for values in (["Custom"], ["Unknown"] + before[1:], before + ["0.5"] * 5 + ["nan"]):
            self.project.write_text("\n".join(values) + "\n", encoding="utf-8")
            with patch("tkinter.messagebox.showerror") as error:
                self.load_project()
                error.assert_called_once()
            self.assertEqual([field.get() for field in fields], before)

    def test_project_round_trip_and_legacy_defaults(self):
        app = self.app
        fields = app["Project_GetFields"]()
        self.set_entry("entry_0", "2.75")
        self.set_entry("entry_6_r", "")  # A project can contain an unfinished edit.
        before = [field.get() for field in fields]
        app["efficiency_opt_water"] = 0.7
        with patch("tkinter.filedialog.asksaveasfilename", return_value=str(self.project)):
            app["file_menu"].invoke("Save")
        self.assertEqual(len(self.project.read_text(encoding="utf-8").splitlines()), 34)
        self.set_entry("entry_0", "8")
        app["efficiency_opt_water"] = 1
        self.load_project()
        self.assertEqual([field.get() for field in fields], before)
        self.assertEqual(app["efficiency_opt_water"], 0.7)
        self.project.write_text("\n".join(before) + "\n", encoding="utf-8-sig")
        self.load_project()
        self.assertEqual([field.get() for field in fields], before)
        self.assertEqual(app["efficiency_opt_water"], 1)

    def test_sweep_uses_form_units_and_publishes_complete_results(self):
        app = self.app
        previous_thrust = app["array_Ft"].copy()
        for i, value in enumerate((2, 5, 1, 10, 1, 20, 1000)):
            self.set_entry(f"entry_{i}_r", value)
        self.set_entry("entry_opt_min", 3)
        self.set_entry("entry_opt_max", 5)
        self.set_entry("entry_opt_itteration", 2)
        app["combobox_variable_opt"].set("Throat")
        app["optimalize"]()
        self.assertEqual(app["error_label_r"].cget("text"), "")
        self.assertEqual(app["array_opt_x"], [3, 4, 5])
        self.assertEqual(app["ax_right"].get_xlabel(), "Throat [mm]")
        self.assertEqual(app["array_Ft"], previous_thrust)
        previous = app["array_opt_Ic"].copy()
        self.assertEqual(len(previous), 3)
        app["combobox_variable_opt"].set("Gas temperature")
        self.set_entry("entry_opt_itteration", 0)
        app["optimalize"]()
        self.assertTrue(app["error_label_r"].cget("text"))
        self.assertEqual(app["array_opt_Ic"], previous)

    def test_invalid_rerun_preserves_complete_single_run(self):
        app = self.app
        for i, value in enumerate((2, 5, 1, 10, 1, 20, 1000)):
            self.set_entry(f"entry_{i}", value)
        app["simulate"]()
        self.assertEqual(app["error_label"].cget("text"), "")
        previous = app["array_Ft"].copy()
        self.assertGreater(len(previous), 1)
        self.assertEqual(min(app["array_V_water"]), 0)
        self.assertEqual(app["array_pressure"][0], 200000)
        for water, gas in zip(app["array_V_water"], app["array_V_air"]):
            self.assertAlmostEqual(water + gas, 0.001, places=14)
        self.set_entry("entry_0", "inf")
        self.set_entry("entry_4", "5")
        app["simulate"]()
        self.assertTrue(app["error_label"].cget("text"))
        self.assertEqual(app["array_Ft"], previous)
        self.assertEqual(len(app["array_time"]), len(previous))
        self.assertEqual(app["engine_dry_mass"], 1)


if __name__ == "__main__":
    unittest.main()
