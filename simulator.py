import math
import os
from pathlib import Path
from tempfile import NamedTemporaryFile
import tkinter as tk
from tkinter import ttk
from tkinter import filedialog
from tkinter import messagebox
from matplotlib.backends.backend_tkagg import FigureCanvasTkAgg
from matplotlib.figure import Figure

# Constants declaration
delta_t = 0.0001
P_atm = float(1*101325)

# Simulation output data
array_time = []
array_Ft = []
array_mass = []
array_temperature = []
array_pressure = []
array_V_water = []
array_V_air = []

# Optimalization output data
array_opt_x = []
array_opt_Ic = []
array_opt_tc = []
array_opt_delta_v = []
array_opt_Ist = []
opt_variable_name = ""

# Export data
engine_name = ""
engine_diameter = 0
engine_lenght = 0
engine_dry_mass = 0
engine_full_mass = 0
engine_manufacturer = ""

# Efficiency data
efficiency_sim_rod = 1
efficiency_sim_water = 1
efficiency_sim_gas = 1

efficiency_opt_rod = 1
efficiency_opt_water = 1
efficiency_opt_gas = 1


def Liquid_CalculateStep(flow, water_volume, gas_volume, equilibrium_volume):
    # Keep the last step within both available inventories.
    volume_to_balance = max(0.0, equilibrium_volume - gas_volume)
    expelled = min(flow * delta_t, water_volume, volume_to_balance)
    if expelled > 0 and gas_volume + expelled == gas_volume and water_volume - expelled == water_volume:
        raise ValueError("Time step is too small to advance the liquid state.")
    return expelled, expelled / flow, expelled == volume_to_balance


# SIMULATION FOR OPTIMALIZATION FUNCTION
def opt_sim(k_const, Rs, water_density, P_ins, At, V_air, V_water, Roc_mass, T, rod_lenght, rod_inside_diameter):

    # Local output variables declaration
    Ic = float(0)
    total_time = float(0)
    delta_v = float(0)

    # Local variables for simulation
    s = float(0.0)
    vrod = float(0.0)

    # V_air fix for existing rod
    V_air = V_air - At * rod_lenght

    if V_air <= 0:
        raise ValueError

    # Define adiabatic constant
    C_const = P_ins * math.pow(V_air, k_const)

    # Calculate mass of air
    mass_air = P_ins * V_air / (T * Rs)
    mass_propelant = mass_air + V_water * water_density

    if(rod_inside_diameter > 0 and rod_lenght > 0):
        while(s < rod_lenght):
            # Update total_time
            total_time = total_time + delta_t

            # Calculate Ft and Ic
            Ft = P_ins * At * efficiency_opt_rod

            # Update impuls
            Ic += Ft * delta_t

            arod = Ft / Roc_mass
            vrod += delta_t * arod
            delta_v = vrod

            s += vrod * delta_t + 0.5 * arod * delta_t * delta_t

    if(rod_inside_diameter == 0 and rod_lenght > 0):
        while(s < rod_lenght):
            total_time = total_time + delta_t

            # Calculate Ft and Ic
            Ft = P_ins * At * efficiency_opt_rod
            Ic += Ft * delta_t

            arod = Ft / Roc_mass
            vrod += delta_t * arod
            delta_v = vrod

            s += vrod * delta_t + 0.5 * arod * delta_t * delta_t

            delta_V = At * vrod * delta_t
            V_air += delta_V

            P_ins = C_const / math.pow(V_air, k_const)

            T = (P_ins * V_air) / (mass_air * Rs)

    equilibrium_volume = math.pow(C_const / P_atm, 1 / k_const)
    while V_water > 0 and P_ins > P_atm:
        flow = At * math.sqrt(2 * (P_ins - P_atm) / water_density)
        expelled, duration, at_balance = Liquid_CalculateStep(flow, V_water, V_air, equilibrium_volume)
        Ft = 2 * At * (P_ins - P_atm) * efficiency_opt_water
        Ic += Ft * duration
        total_time += duration
        Roc_mass -= expelled * water_density
        delta_v += duration * Ft / Roc_mass
        V_air += expelled
        V_water -= expelled
        P_ins = P_atm if at_balance else C_const * math.pow(V_air, -k_const)
        T = P_ins * V_air / (mass_air * Rs)

    # Loop for Mach 1 on exit
    while(P_ins > P_atm and P_ins/P_atm >= math.pow((k_const+1)/2, k_const/(k_const-1))):
        total_time = total_time + delta_t

        Tt = T * 2 / (k_const + 1)

        dot_m = P_ins * At * math.pow(2/(k_const+1), 0.5 * (k_const+1)/(k_const-1)) * math.sqrt(k_const/(Rs*T))

        ve_air = math.sqrt(k_const * Rs * Tt)

        P_throat = math.pow(2 / (k_const + 1), k_const / (k_const - 1)) * P_ins
        Ft = (dot_m * ve_air + At * (P_throat - P_atm)) * efficiency_opt_gas
        Ic += Ft * delta_t

        delta_m = dot_m * delta_t

        # Update rocket mass
        Roc_mass = Roc_mass - delta_m

         # Update delta_v
        delta_v = delta_v + delta_t * Ft / Roc_mass

        mass_air = mass_air - delta_m

        T = (P_ins / Rs) * math.pow(V_air / (mass_air + delta_m), k_const) * math.pow(V_air / mass_air, 1 - k_const)

        P_ins = mass_air * Rs * T / V_air

    while(P_ins > P_atm):
        total_time = total_time + delta_t

        Mach = math.sqrt(2 / (k_const-1) * (math.pow(P_ins / P_atm, (k_const-1) / k_const) - 1))

        Tt = T / (1 + 0.5 * (k_const-1) * Mach * Mach)

        ve_air = Mach * math.sqrt(k_const * Rs * Tt)

        density_chamber = mass_air / V_air
        density_throat = density_chamber / math.pow(1 + 0.5 * (k_const - 1) * Mach * Mach, 1 / (k_const-1))

        dot_m = At * density_throat * ve_air

        Ft = dot_m * ve_air * efficiency_opt_gas
        Ic += Ft * delta_t

        delta_m = dot_m * delta_t

        # Update rocket mass
        Roc_mass = Roc_mass - delta_m

        # Update delta_v
        delta_v = delta_v + delta_t * Ft / Roc_mass

        mass_air = mass_air - delta_m

        T = (P_ins / Rs) * math.pow(V_air / (mass_air + delta_m), k_const) * math.pow(V_air / mass_air, 1 - k_const)

        P_ins = mass_air * Rs * T / V_air

    return [Ic, total_time, Ic / (mass_propelant * 9.81), delta_v]


def Gas_ReadProperties(name, ratio_entry, constant_entry):
    if name == "Custom":
        return float(ratio_entry.get()), float(constant_entry.get())
    properties = {
        "Air": (1.4, 287), "Argon": (1.67, 208), "Helium": (1.66, 2077),
        "Hydrogen": (1.41, 4124), "Nitrogen": (1.4, 297), "CO2": (1.3, 188),
        "Xenon": (1.65, 8.314462618 / 0.131293),
    }
    if name not in properties:
        raise ValueError("Unknown gas.")
    return properties[name]


# MAIN OPTIMALIZATION FUNCTION
def optimalize():
    global opt_variable_name

    try:
        k_const, Rs = Gas_ReadProperties(choosen_gas_opt.get(), entry_combobox1_opt, entry_combobox2_opt)
        water_density = float(entry_6_r.get())

        # Keep the grid in the units shown in the form. Convert one point at a time.
        entries = (entry_0_r, entry_1_r, entry_2_r, entry_3_r, entry_4_r, entry_5_r)
        parameters = {name: float(entry.get()) for name, entry in zip(options_variable_opt, entries)}
        rod_length = float(entry_launch_lenght_opt.get()) / 1000
        rod_diameter = float(entry_launch_diameter_opt.get()) / 1000
        variable = choosen_opt_variable.get()
        lower = float(entry_opt_min.get())
        upper = float(entry_opt_max.get())
        intervals = int(entry_opt_itteration.get())
        if variable not in parameters or intervals < 1 or upper <= lower:
            raise ValueError
        if not all(math.isfinite(v) for v in (lower, upper, upper - lower, k_const, Rs,
                                              water_density, rod_length, rod_diameter)):
            raise ValueError
        if k_const <= 1 or Rs <= 0 or water_density <= 0 or rod_length < 0 or rod_diameter < 0:
            raise ValueError

        x_values, impulses, durations, specific_impulses, velocity_changes = [], [], [], [], []
        for index in range(intervals + 1):
            x = upper if index == intervals else lower + (upper - lower) * (index / intervals)
            parameters[variable] = x
            pressure = parameters["Pressure"] * 100000
            diameter = parameters["Throat"] / 1000
            volume = parameters["Volume"] / 1000
            fill = parameters["Water content"] / 100
            dry_mass = parameters["Dry mass"]
            temperature = parameters["Gas temperature"] + 273.15
            if not all(math.isfinite(v) for v in (pressure, diameter, volume, fill, dry_mass, temperature)):
                raise ValueError
            if min(pressure, diameter, volume, dry_mass, temperature) <= 0 or not 0 <= fill < 1:
                raise ValueError
            if rod_diameter >= diameter:
                raise ValueError
            area = math.pi * (diameter / 2) ** 2
            water = volume * fill
            air = volume - water
            free_air = air - area * rod_length
            if free_air <= 0 or area <= 0:
                raise ValueError
            mass = dry_mass + water * water_density + pressure * free_air / (temperature * Rs)
            impulse, duration, specific, velocity = opt_sim(
                k_const, Rs, water_density, pressure, area, air, water, mass, temperature,
                rod_length, rod_diameter)
            x_values.append(x)
            impulses.append(impulse)
            durations.append(duration)
            specific_impulses.append(specific)
            velocity_changes.append(velocity)

        units = ("bar", "mm", "L", "%", "kg", "°C")
        opt_variable_name = f"{variable} [{units[options_variable_opt.index(variable)]}]"
        array_opt_x[:] = x_values
        array_opt_Ic[:] = impulses
        array_opt_tc[:] = durations
        array_opt_Ist[:] = specific_impulses
        array_opt_delta_v[:] = velocity_changes
        plot_opt_Ic()

        # Erase error message
        error_label_r.config(text="")
    except (ValueError, ArithmeticError):
        # Handle the case where entered value is not valid
        error_label_r.config(text="Invalid input.")


def plot_opt_Ic():
    try:
        # Clear the previous plot
        ax_right.clear()

        # Plot the new data
        ax_right.plot(array_opt_x, array_opt_Ic, linestyle='-', color='b')

        # Set labels and title
        ax_right.set_xlabel(opt_variable_name)
        ax_right.set_ylabel('Ic[Ns]')
        ax_right.set_title('Graph of impulse')

        # Update the canvas
        canvas_right.draw()

        # Erase error message
        error_label_r.config(text="")

    except ValueError:
        # Handle the case where the entered value is not a valid float
        error_label_r.config(text="Invalid input.")

def plot_opt_tc():
    try:
        # Clear the previous plot
        ax_right.clear()

        # Plot the new data
        ax_right.plot(array_opt_x, array_opt_tc, linestyle='-', color='b')

        # Set labels and title
        ax_right.set_xlabel(opt_variable_name)
        ax_right.set_ylabel('Total time[s]')
        ax_right.set_title('Graph of time')

        # Update the canvas
        canvas_right.draw()

        # Erase error message
        error_label_r.config(text="")

    except ValueError:
        # Handle the case where the entered value is not a valid float
        error_label_r.config(text="Invalid input.")

def plot_opt_Ist():
    try:
        # Clear the previous plot
        ax_right.clear()

        # Plot the new data
        ax_right.plot(array_opt_x, array_opt_Ist, linestyle='-', color='b')

        # Set labels and title
        ax_right.set_xlabel(opt_variable_name)
        ax_right.set_ylabel('Specific impuls[s]')
        ax_right.set_title('Graph of specific impulse')

        # Update the canvas
        canvas_right.draw()

        # Erase error message
        error_label_r.config(text="")

    except ValueError:
        # Handle the case where the entered value is not a valid float
        error_label_r.config(text="Invalid input.")

def plot_opt_delta_v():
    try:
        # Clear the previous plot
        ax_right.clear()

        # Plot the new data
        ax_right.plot(array_opt_x, array_opt_delta_v, linestyle='-', color='b')

        # Set labels and title
        ax_right.set_xlabel(opt_variable_name)
        ax_right.set_ylabel('Delta v[m/s]')
        ax_right.set_title('Graph of delta v')

        # Update the canvas
        canvas_right.draw()

        # Erase error message
        error_label_r.config(text="")

    except ValueError:
        # Handle the case where the entered value is not a valid float
        error_label_r.config(text="Invalid input.")



# MAIN SIMULATION FUNCTION
def simulate():
    global engine_dry_mass
    global engine_full_mass
    # Output variables declaration
    Ic = float(0)
    total_time = float(0)
    delta_v = float(0)

    try:
        k_const, Rs = Gas_ReadProperties(choosen_gas.get(), entry_combobox1, entry_combobox2)
        water_density = float(entry_6.get())
    
        times, forces, masses, temperatures, pressures, water_volumes, gas_volumes = (
            [], [], [], [], [], [], []
        )

        # Entry values read
        P_ins = float(entry_0.get())*100000
        At = math.pi * (0.001 * float(entry_1.get()) / 2) ** 2
        V_total = float(entry_2.get())*0.001
        water_content = float(entry_3.get()) * 0.01
        V_air = V_total - water_content * V_total
        V_water = water_content * V_total
        dry_mass = float(entry_4.get())
        T = float(entry_5.get())+273.15
        rod_lenght = float(entry_launch_lenght.get()) * 0.001
        rod_inside_diameter = float(entry_launch_diameter.get()) * 0.001


        # Error safety net
        if not all(math.isfinite(value) for value in
                   (P_ins, k_const, Rs, water_density, At, V_total, water_content, dry_mass,
                    T, rod_inside_diameter, rod_lenght)):
            raise ValueError
        if(P_ins <= 0):
            raise ValueError
        if(k_const <= 1):
            raise ValueError
        if(Rs <= 0):
            raise ValueError
        if(water_density <= 0):
            raise ValueError
        if(At <= 0):
            raise ValueError
        if(V_total <= 0):
            raise ValueError
        if(water_content < 0 or water_content >= 1):
            raise ValueError
        if(dry_mass <= 0):
            raise ValueError
        if(T <= 0):
            raise ValueError
        if(rod_inside_diameter < 0):
            raise ValueError
        if(rod_lenght < 0):
            raise ValueError
        if(rod_inside_diameter >= 0.001 * float(entry_1.get())):
            raise ValueError
        
        s = float(0.0)
        vrod = float(0.0)

        # V_air fix for existing rod
        V_air = V_air - At * rod_lenght

        if V_air <= 0:
            raise ValueError

        # Define adiabatic constant
        C_const = P_ins * math.pow(V_air, k_const)

        # Calculate mass of air
        mass_air = P_ins * V_air / (T * Rs)
        mass_propelant = mass_air + V_water * water_density

        Roc_mass = dry_mass + mass_propelant
        full_mass = Roc_mass

        if(rod_inside_diameter > 0 and rod_lenght > 0):
            while(s < rod_lenght):
                # Array update
                times.append(total_time)
                total_time = total_time + delta_t
                
                water_volumes.append(V_water)
                gas_volumes.append(V_air)

                masses.append(Roc_mass)
                pressures.append(P_ins)
                temperatures.append(T)

                # Calculate Ft and Ic
                Ft = (P_ins * At) * efficiency_sim_rod
                forces.append(Ft)
                Ic += Ft * delta_t

                arod = Ft / Roc_mass
                vrod += delta_t * arod
                delta_v = vrod

                s += vrod * delta_t + 0.5 * arod * delta_t * delta_t

        if(rod_inside_diameter == 0 and rod_lenght > 0):
            while(s < rod_lenght):
                # Array update
                times.append(total_time)
                total_time = total_time + delta_t

                masses.append(Roc_mass)
                gas_volumes.append(V_air)
                water_volumes.append(V_water)
                
                temperatures.append(T)
                pressures.append(P_ins)

                # Calculate Ft and Ic
                Ft = (P_ins * At) * efficiency_sim_rod
                forces.append(Ft)
                Ic += Ft * delta_t

                arod = Ft / Roc_mass
                vrod = vrod + delta_t * arod
                delta_v = vrod

                #print(str(delta_v)+" "+ str(arod)+ " "+ str(vrod))

                s += vrod * delta_t + 0.5 * arod * delta_t * delta_t

                delta_V = At * vrod * delta_t
                V_air += delta_V

                P_ins = C_const / math.pow(V_air, k_const)

                T = (P_ins * V_air) / (mass_air * Rs)


        equilibrium_volume = math.pow(C_const / P_atm, 1 / k_const)
        while V_water > 0 and P_ins > P_atm:
            flow = At * math.sqrt(2 * (P_ins - P_atm) / water_density)
            expelled, duration, at_balance = Liquid_CalculateStep(flow, V_water, V_air, equilibrium_volume)
            Ft = 2 * At * (P_ins - P_atm) * efficiency_sim_water
            times.append(total_time)
            forces.append(Ft)
            masses.append(Roc_mass)
            pressures.append(P_ins)
            temperatures.append(T)
            water_volumes.append(V_water)
            gas_volumes.append(V_air)

            Ic += Ft * duration
            total_time += duration
            Roc_mass -= expelled * water_density
            delta_v += duration * Ft / Roc_mass
            V_air += expelled
            V_water -= expelled
            P_ins = P_atm if at_balance else C_const * math.pow(V_air, -k_const)
            T = P_ins * V_air / (mass_air * Rs)

        # Loop for Mach 1 on exit
        while(P_ins > P_atm and P_ins/P_atm >= math.pow((k_const+1)/2, k_const/(k_const-1))):
            # Update time array for plot
            masses.append(Roc_mass)
            pressures.append(P_ins)
            temperatures.append(T)
            times.append(total_time)
            total_time = total_time + delta_t 

            # Add values that are not changing for plot            
            water_volumes.append(V_water)
            gas_volumes.append(V_air)


            Tt = T * 2 / (k_const + 1)

            dot_m = P_ins * At * math.pow(2/(k_const+1), 0.5 * (k_const+1)/(k_const-1)) * math.sqrt(k_const/(Rs*T))
            #print(str(dot_m))
            ve_air = math.sqrt(k_const * Rs * Tt)
            #print(str(ve_air))
            P_throat = math.pow(2 / (k_const + 1), k_const / (k_const - 1)) * P_ins
            Ft = (dot_m * ve_air + At * (P_throat - P_atm)) * efficiency_sim_gas
            #print(str(Ft) + " " +str(At*(P_throat - P_atm)))
            forces.append(Ft)
            Ic += Ft * delta_t
            
            delta_m = dot_m * delta_t
            
            # Update rocket mass
            Roc_mass = Roc_mass - delta_m

             # Update delta_v
            delta_v = delta_v + delta_t * Ft / Roc_mass

            mass_air = mass_air - delta_m


            T = (P_ins / Rs) * math.pow(V_air / (mass_air + delta_m), k_const) * math.pow(V_air / mass_air, 1 - k_const)

            P_ins = mass_air * Rs * T / V_air

        #print("\n")
        
        # Loop for sub Mach 1 on exit
        while(P_ins > P_atm):     
            # Update time array for plot
            masses.append(Roc_mass)
            pressures.append(P_ins)
            temperatures.append(T)
            times.append(total_time)
            total_time = total_time + delta_t 

            # Add values that are not changing for plot           
            water_volumes.append(V_water)
            gas_volumes.append(V_air)

            Mach = math.sqrt(2 / (k_const-1) * (math.pow(P_ins / P_atm, (k_const-1) / k_const) - 1))
            #print(str(Mach))

            Tt = T / (1 + 0.5 * (k_const-1) * Mach * Mach)

            ve_air = Mach * math.sqrt(k_const * Rs * Tt)
            #print(str(ve_air))
            density_chamber = mass_air / V_air
            density_throat = density_chamber / math.pow(1 + 0.5 * (k_const - 1) * Mach * Mach, 1 / (k_const-1))

            dot_m = At * density_throat * ve_air
            #print(str(dot_m))

            Ft = (dot_m * ve_air) * efficiency_sim_gas
            #print(str(Ft))
            forces.append(Ft)
            Ic += Ft * delta_t

            delta_m = dot_m * delta_t

            # Update rocket mass
            Roc_mass = Roc_mass - delta_m

            # Update delta_v
            delta_v = delta_v + delta_t * Ft / Roc_mass

            mass_air = mass_air - delta_m

            T = (P_ins / Rs) * math.pow(V_air / (mass_air + delta_m), k_const) * math.pow(V_air / mass_air, 1 - k_const)

            P_ins = mass_air * Rs * T / V_air



        specific_impulse = Ic / (mass_propelant * 9.81)
        text_widget_output = (
            f"Ic = {Ic:.2f} Ns\ntc = {total_time:.2f} s\n"
            f"Ist = {specific_impulse:.2f} s\ndelta_v = {delta_v:.2f} m/s\n\n"
        )
        array_time[:] = times
        array_Ft[:] = forces
        array_mass[:] = masses
        array_temperature[:] = temperatures
        array_pressure[:] = pressures
        array_V_water[:] = water_volumes
        array_V_air[:] = gas_volumes
        engine_dry_mass = dry_mass
        engine_full_mass = full_mass
        error_label.config(text="")

        text_widget.insert("1.0", text_widget_output)
        
        plot_Ft()

    except (ValueError, ArithmeticError):
        # Handle the case where entered value is not valid
        error_label.config(text="Invalid input.")

def plot_Ft():
    try:
        # Clear the previous plot
        ax_left.clear()

        # Plot the new data
        ax_left.plot(array_time, array_Ft, linestyle='-', color='b')

        # Set labels and title
        ax_left.set_xlabel('Time[s]')
        ax_left.set_ylabel('Thrust[N]')
        ax_left.set_title('Graph of thrust')

        # Update the canvas
        canvas_left.draw()

        # Erase error message
        error_label.config(text="")

    except ValueError:
        # Handle the case where the entered value is not a valid float
        error_label.config(text="Invalid input.")


def plot_mass():
    try:
        # Clear the previous plot
        ax_left.clear()

        # Plot the new data
        ax_left.plot(array_time, array_mass, linestyle='-', color='b')

        # Set labels and title
        ax_left.set_xlabel('Time[s]')
        ax_left.set_ylabel('Mass[kg]')
        ax_left.set_title('Graph of mass')

        # Update the canvas
        canvas_left.draw()

        # Erase error message
        error_label.config(text="")

    except ValueError:
        # Handle the case where the entered value is not a valid float
        error_label.config(text="Invalid input.")

def plot_temperature():
    try:
        # Clear the previous plot
        ax_left.clear()

        # Plot the new data
        ax_left.plot(array_time, array_temperature, linestyle='-', color='b')

        # Set labels and title
        ax_left.set_xlabel('Time[s]')
        ax_left.set_ylabel('Temperature[K]')
        ax_left.set_title('Graph of temperature')

        # Update the canvas
        canvas_left.draw()

        # Erase error message
        error_label.config(text="")

    except ValueError:
        # Handle the case where the entered value is not a valid float
        error_label.config(text="Invalid input.")


def plot_pressure():
    try:
        # Clear the previous plot
        ax_left.clear()

        pressure_bar = [pressure_pa / 100000 for pressure_pa in array_pressure]
        ax_left.plot(array_time, pressure_bar, linestyle='-', color='b')

        # Set labels and title
        ax_left.set_xlabel('Time[s]')
        ax_left.set_ylabel('Pressure[bar]')
        ax_left.set_title('Graph of pressure')

        # Update the canvas
        canvas_left.draw()

        # Erase error message
        error_label.config(text="")

    except ValueError:
        # Handle the case where the entered value is not a valid float
        error_label.config(text="Invalid input.")


def plot_volume():
    try:
        # Clear the previous plot
        ax_left.clear()

        # Plot the new data
        ax_left.plot(array_time, array_V_water, linestyle='-', color='b', label = "Water")
        ax_left.plot(array_time, array_V_air, linestyle='-', color='c', label = "Air")
        
        # Set labels and title
        ax_left.set_xlabel('Time[s]')
        ax_left.set_ylabel('Volume in m^3')
        ax_left.set_title('Graph of volume')
        ax_left.legend()
        # Update the canvas
        canvas_left.draw()  

        # Erase error message
        error_label.config(text="")

    except ValueError:
        # Handle the case where the entered value is not a valid float
        error_label.config(text="Invalid input.")


def Project_GetFields():
    # Positional order is the on-disk contract with the original 28-line format.
    return (
        combobox, entry_combobox1, entry_combobox2, entry_launch_lenght,
        entry_launch_diameter, entry_0, entry_1, entry_2, entry_3, entry_4, entry_5, entry_6,
        combobox_variable_opt, entry_opt_min, entry_opt_max, entry_opt_itteration,
        combobox_gas_opt, entry_combobox1_opt, entry_combobox2_opt, entry_launch_lenght_opt,
        entry_launch_diameter_opt, entry_0_r, entry_1_r, entry_2_r, entry_3_r, entry_4_r,
        entry_5_r, entry_6_r,
    )


def Efficiency_ParseValues(values):
    coefficients = tuple(float(value) for value in values)
    if not all(0 < value <= 1 for value in coefficients):
        raise ValueError("Efficiency coefficients must be greater than 0 and at most 1.")
    return coefficients


def save_to_file():
    file_path = filedialog.asksaveasfilename(defaultextension=".txt", filetypes=[("Text files", "*.txt")])
    if not file_path:
        return

    fields = [widget.get() for widget in Project_GetFields()]
    fields.extend(map(str, (efficiency_sim_rod, efficiency_sim_water, efficiency_sim_gas,
                            efficiency_opt_rod, efficiency_opt_water, efficiency_opt_gas)))
    temporary_path = None
    try:
        with NamedTemporaryFile(mode="w", encoding="utf-8", dir=Path(file_path).parent,
                                delete=False) as output:
            temporary_path = Path(output.name)
            output.write("\n".join(fields) + "\n")
        os.replace(temporary_path, file_path)
    except OSError as error:
        messagebox.showerror("Save project", str(error))
    finally:
        if temporary_path is not None:
            temporary_path.unlink(missing_ok=True)


def load_from_file():
    global efficiency_sim_rod, efficiency_sim_water, efficiency_sim_gas
    global efficiency_opt_rod, efficiency_opt_water, efficiency_opt_gas

    file_path = filedialog.askopenfilename(filetypes=[("Text files", "*.txt")])
    if not file_path:
        return

    fields = Project_GetFields()
    try:
        values = Path(file_path).read_text(encoding="utf-8-sig").splitlines()
        if len(values) not in (len(fields), len(fields) + 6):
            raise ValueError("Expected 28 project fields and optionally six efficiency coefficients.")
        coefficients = Efficiency_ParseValues(values[len(fields):] or [1] * 6)
        # Entries may contain an unfinished edit. Only the read-only selectors constrain text.
        for index, widget in enumerate(fields):
            if isinstance(widget, ttk.Combobox) and values[index] not in widget.cget("values"):
                if widget is not combobox_variable_opt or values[index]:
                    raise ValueError(f"Unknown selection on line {index + 1}.")
    except (OSError, ValueError) as error:
        messagebox.showerror("Load project", str(error))
        return

    for widget, value in zip(fields, values):
        if isinstance(widget, ttk.Combobox):
            widget.set(value)
        else:
            widget.delete(0, tk.END)
            widget.insert(0, value)
    (efficiency_sim_rod, efficiency_sim_water, efficiency_sim_gas,
     efficiency_opt_rod, efficiency_opt_water, efficiency_opt_gas) = coefficients


def export_to_file():
    entry_window = tk.Toplevel(root)
    entry_window.title("Export data")

    label_export_name = ttk.Label(entry_window, text="Engine name:")
    label_export_name.grid(row=0, column=0, columnspan=2, pady=5, sticky="w")

    entry_export_name = ttk.Entry(entry_window, width=10)
    entry_export_name.grid(row=0, column=2, pady=5)
    entry_export_name.insert(0, "0")  # Initialize with a default value

    label_export_diameter = ttk.Label(entry_window, text="Engine diameter[mm]:")
    label_export_diameter.grid(row=1, column=0, columnspan=2, pady=5, sticky="w")

    entry_export_diameter = ttk.Entry(entry_window, width=10)
    entry_export_diameter.grid(row=1, column=2, pady=5)
    entry_export_diameter.insert(0, "0")  # Initialize with a default value

    label_export_lenght = ttk.Label(entry_window, text="Engine lenght:")
    label_export_lenght.grid(row=2, column=0, columnspan=2, pady=5, sticky="w")

    entry_export_lenght = ttk.Entry(entry_window, width=10)
    entry_export_lenght.grid(row=2, column=2, pady=5)
    entry_export_lenght.insert(0, "0")  # Initialize with a default value

    label_export_man = ttk.Label(entry_window, text="Engine manufacturer:")
    label_export_man.grid(row=3, column=0, columnspan=2, pady=5, sticky="w")

    entry_export_man = ttk.Entry(entry_window, width=10)
    entry_export_man.grid(row=3, column=2, pady=5)
    entry_export_man.insert(0, "0")  # Initialize with a default value



    ok_button = ttk.Button(entry_window, text="OK", command=lambda: save_and_close(entry_export_name, entry_export_diameter, entry_export_lenght, entry_export_man, entry_window))
    ok_button.grid(row=4, column=1, columnspan=2, pady=10)
    
def save_and_close(entry_export_name, entry_export_diameter, entry_export_lenght, entry_export_man, window):
    global engine_name
    global engine_diameter
    global engine_lenght
    global engine_manufacturer
    engine_name = entry_export_name.get()
    engine_diameter = entry_export_diameter.get()
    engine_lenght = entry_export_lenght.get()
    engine_manufacturer = entry_export_man.get()

    # Expect error
    try:
        if(float(engine_diameter) <= 0 ):
            raise ValueError
        if(float(engine_lenght) <= 0):
            raise ValueError
        
        save_to_export()
        window.destroy()
    except ValueError:
        messagebox.showinfo("Error", "Wrong input.")




def save_to_export():
    file_path = filedialog.asksaveasfilename(defaultextension=".eng", filetypes=[("Text files", "*.eng")])
    if file_path:
        with open(file_path, "w") as file:
            file.write(engine_name + " ")
            file.write(str(engine_diameter) + " ")
            file.write(str(engine_lenght) + " ")
            file.write("P" + " ")
            file.write(str(engine_dry_mass) + " ")
            file.write(str(engine_full_mass) + " ")
            file.write(engine_manufacturer + "\n")
            
            for el_t, el_F in zip(array_time, array_Ft):
                file.write(str(el_t) + " " + str(el_F) + "\n")

def efficiency_sim_window():
    entry_window = tk.Toplevel(root)
    entry_window.title("Efficiency Simulation")

    label_export_name = ttk.Label(entry_window, text="Launch rod efficiency (0 < value <= 1):")
    label_export_name.grid(row=0, column=0, columnspan=2, pady=5, sticky="w")

    entry_export_name = ttk.Entry(entry_window, width=10)
    entry_export_name.grid(row=0, column=2, pady=5)
    entry_export_name.insert(0, str(efficiency_sim_rod))  # Initialize with a default value

    label_export_diameter = ttk.Label(entry_window, text="Liquid phase efficiency (0 < value <= 1):")
    label_export_diameter.grid(row=1, column=0, columnspan=2, pady=5, sticky="w")

    entry_export_diameter = ttk.Entry(entry_window, width=10)
    entry_export_diameter.grid(row=1, column=2, pady=5)
    entry_export_diameter.insert(0, str(efficiency_sim_water))  # Initialize with a default value

    label_export_lenght = ttk.Label(entry_window, text="Gas phase efficiency (0 < value <= 1):")
    label_export_lenght.grid(row=2, column=0, columnspan=2, pady=5, sticky="w")

    entry_export_lenght = ttk.Entry(entry_window, width=10)
    entry_export_lenght.grid(row=2, column=2, pady=5)
    entry_export_lenght.insert(0, str(efficiency_sim_gas))  # Initialize with a default value

    ok_button = ttk.Button(entry_window, text="OK", command=lambda: efficiency_sim_save(entry_export_name, entry_export_diameter, entry_export_lenght, entry_window))
    ok_button.grid(row=4, column=1, columnspan=2, pady=10)
    
def efficiency_sim_save(entry_export_name, entry_export_diameter, entry_export_lenght, window):
    global efficiency_sim_rod
    global efficiency_sim_water
    global efficiency_sim_gas
    
    try:
        coefficients = Efficiency_ParseValues((entry_export_name.get(), entry_export_diameter.get(),
                                               entry_export_lenght.get()))
    except ValueError as error:
        messagebox.showerror("Efficiency", str(error))
        return
    efficiency_sim_rod, efficiency_sim_water, efficiency_sim_gas = coefficients
    window.destroy()



def efficiency_opt_window():
    entry_window = tk.Toplevel(root)
    entry_window.title("Efficiency Optimalization")

    label_export_name = ttk.Label(entry_window, text="Launch rod efficiency (0 < value <= 1):")
    label_export_name.grid(row=0, column=0, columnspan=2, pady=5, sticky="w")

    entry_export_name = ttk.Entry(entry_window, width=10)
    entry_export_name.grid(row=0, column=2, pady=5)
    entry_export_name.insert(0, str(efficiency_opt_rod))  # Initialize with a default value

    label_export_diameter = ttk.Label(entry_window, text="Liquid phase efficiency (0 < value <= 1):")
    label_export_diameter.grid(row=1, column=0, columnspan=2, pady=5, sticky="w")

    entry_export_diameter = ttk.Entry(entry_window, width=10)
    entry_export_diameter.grid(row=1, column=2, pady=5)
    entry_export_diameter.insert(0, str(efficiency_opt_water))  # Initialize with a default value

    label_export_lenght = ttk.Label(entry_window, text="Gas phase efficiency (0 < value <= 1):")
    label_export_lenght.grid(row=2, column=0, columnspan=2, pady=5, sticky="w")

    entry_export_lenght = ttk.Entry(entry_window, width=10)
    entry_export_lenght.grid(row=2, column=2, pady=5)
    entry_export_lenght.insert(0, str(efficiency_opt_gas))  # Initialize with a default value

    ok_button = ttk.Button(entry_window, text="OK", command=lambda: efficiency_opt_save(entry_export_name, entry_export_diameter, entry_export_lenght, entry_window))
    ok_button.grid(row=4, column=1, columnspan=2, pady=10)
    
def efficiency_opt_save(entry_export_name, entry_export_diameter, entry_export_lenght, window):
    global efficiency_opt_rod
    global efficiency_opt_water
    global efficiency_opt_gas
    
    try:
        coefficients = Efficiency_ParseValues((entry_export_name.get(), entry_export_diameter.get(),
                                               entry_export_lenght.get()))
    except ValueError as error:
        messagebox.showerror("Efficiency", str(error))
        return
    efficiency_opt_rod, efficiency_opt_water, efficiency_opt_gas = coefficients
    window.destroy()


# Create the main Tkinter window
root = tk.Tk()
root.title("Water Rocket Simulator")

menubar = tk.Menu(root)

file_menu = tk.Menu(menubar, tearoff=0)
file_menu.add_command(label="Save", command=save_to_file)
file_menu.add_command(label="Load", command=load_from_file)
file_menu.add_command(label="Export as .eng", command=lambda: export_to_file())

menubar.add_cascade(label="File", menu=file_menu)

root.config(menu=menubar)


# Set the window size to full screen
screen_width = root.winfo_screenwidth()
screen_height = root.winfo_screenheight()
root.geometry(f"{screen_width}x{screen_height}")

##########################################################################
# LEFT
##########################################################################

frame_simulate = ttk.Frame(root, padding="10")
frame_simulate.grid(row=1, column=0, sticky=(tk.W, tk.E, tk.N, tk.S))

simulate_button = ttk.Button(frame_simulate, text="Simulate", command=simulate)
simulate_button.grid(row=0, column=0, columnspan=1, pady=5, sticky="w")

efficiency_button = ttk.Button(frame_simulate, text="Efficiency", command=efficiency_sim_window)
efficiency_button.grid(row=0, column=2, columnspan=1, pady=5, sticky="w")

# Create a label for displaying the selected option
label_gas = ttk.Label(frame_simulate, text="Choose a gas:")
label_gas.grid(row=1, column=0, columnspan=2, pady=5, sticky="w")

# Create a StringVar to hold the selected value from the combobox
default_option = "Air"
choosen_gas = tk.StringVar(value=default_option)

# Create a combobox (dropdown menu)
options = ["Air", "Argon", "Helium", "Hydrogen", "Nitrogen", "CO2", "Xenon", "Custom"]
combobox = ttk.Combobox(frame_simulate, textvariable=choosen_gas, values=options, state="readonly", width=7)
combobox.grid(row=1, column=2, columnspan=2, pady=5, sticky="w")

label_custom_gas_info = ttk.Label(frame_simulate, text="Custom gas data:")
label_custom_gas_info.grid(row=3, column=0, columnspan=2, pady=5, sticky="w")

label_combobox1 = ttk.Label(frame_simulate, text="Specific heat ratio:")
label_combobox1.grid(row=4, column=0, columnspan=2, pady=5, sticky="w")

entry_combobox1 = ttk.Entry(frame_simulate, width=10)
entry_combobox1.grid(row=4, column=2, pady=5)
entry_combobox1.insert(0, "0")  # Initialize with a default value
# combobox.bind("<<ComboboxSelected>>", change_gas)

label_combobox2 = ttk.Label(frame_simulate, text="Spec. gas const[J/(kg*K)]:")
label_combobox2.grid(row=5, column=0, columnspan=2, pady=5, sticky="w")

entry_combobox2 = ttk.Entry(frame_simulate, width=10)
entry_combobox2.grid(row=5, column=2, pady=5)
entry_combobox2.insert(0, "0")  # Initialize with a default value

# Launch rod data
label_launch_lenght = ttk.Label(frame_simulate, text="Launch rod lenght[mm]:")
label_launch_lenght.grid(row=6, column=0, columnspan=2, pady=5, sticky="w")

entry_launch_lenght = ttk.Entry(frame_simulate, width=10)
entry_launch_lenght.grid(row=6, column=2, pady=5)
entry_launch_lenght.insert(0, "0")  # Initialize with a default value

label_launch_diameter = ttk.Label(frame_simulate, text="Rod inside diameter[mm]:")
label_launch_diameter.grid(row=7, column=0, columnspan=2, pady=5, sticky="w")

entry_launch_diameter = ttk.Entry(frame_simulate, width=10)
entry_launch_diameter.grid(row=7, column=2, pady=5)
entry_launch_diameter.insert(0, "0")  # Initialize with a default value

# Create and pack widgets on the left side
frame_left = ttk.Frame(root, padding="10")
frame_left.grid(row=1, column=1, sticky=(tk.W, tk.E, tk.N, tk.S))

label_0 = ttk.Label(frame_left, text="Pressure[bar]:")
label_0.grid(row=0, column=0, columnspan=2, pady=5, sticky="w")

entry_0 = ttk.Entry(frame_left, width=10)
entry_0.grid(row=0, column=2, pady=5)
entry_0.insert(0, "0")  # Initialize with a default value

label_1 = ttk.Label(frame_left, text="Throat diameter[mm]:")
label_1.grid(row=1, column=0, columnspan=2, pady=5, sticky="w")

entry_1 = ttk.Entry(frame_left, width=10)
entry_1.grid(row=1, column=2, pady=5)
entry_1.insert(0, "0")  # Initialize with a default value

label_2 = ttk.Label(frame_left, text="Total volume[l]:")
label_2.grid(row=2, column=0, columnspan=2,  pady=5, sticky="w")

entry_2 = ttk.Entry(frame_left, width=10)
entry_2.grid(row=2, column=2, pady=5)
entry_2.insert(0, "0")  # Initialize with a default value

label_3 = ttk.Label(frame_left, text="Water content[%]:")
label_3.grid(row=3, column=0, columnspan=2, pady=5, sticky="w")

entry_3 = ttk.Entry(frame_left, width=10)
entry_3.grid(row=3, column=2, pady=5)
entry_3.insert(0, "0")  # Initialize with a default value

label_4 = ttk.Label(frame_left, text="Dry mass[kg]:")
label_4.grid(row=4, column=0, columnspan=2, pady=5, sticky="w")

entry_4 = ttk.Entry(frame_left, width=10)
entry_4.grid(row=4, column=2, pady=5)
entry_4.insert(0, "0")  # Initialize with a default value

# Updated row number for Label and Entry
label_5 = ttk.Label(frame_left, text="Temperature[C]:")
label_5.grid(row=5, column=0, columnspan=2, pady=5, sticky="w")

entry_5 = ttk.Entry(frame_left, width=10)
entry_5.grid(row=5, column=2, pady=5)
entry_5.insert(0, "0")  # Initialize with a default value

# Custom water_density
label_6 = ttk.Label(frame_left, text="Liquid density[kg/m^3]:")
label_6.grid(row=6, column=0, columnspan=2, pady=5, sticky="w")

entry_6 = ttk.Entry(frame_left, width=10)
entry_6.grid(row=6, column=2, pady=5)
entry_6.insert(0, "1000")  # Initialize with a default value

frame_button = ttk.Frame(root, padding="10")
frame_button.grid(row=1, column=2, sticky=(tk.W, tk.E, tk.N, tk.S))

# Adjusted row numbers for the following buttons
plot_button = ttk.Button(frame_button, text="Plot Thrust", command=plot_Ft)
plot_button.grid(row=1, column=0, columnspan=2, pady=5, sticky="w")

plot_button = ttk.Button(frame_button, text="Plot Pressure", command=plot_pressure)
plot_button.grid(row=2, column=0, columnspan=2, pady=5, sticky="w")

plot_button = ttk.Button(frame_button, text="Plot Volume", command=plot_volume)
plot_button.grid(row=3, column=0, columnspan=2, pady=5, sticky="w")

plot_button = ttk.Button(frame_button, text="Plot Mass", command=plot_mass)
plot_button.grid(row=4, column=0, columnspan=2, pady=5, sticky="w")

plot_button = ttk.Button(frame_button, text="Plot Temperature", command=plot_temperature)
plot_button.grid(row=5, column=0, columnspan=2, pady=5,sticky="w")

# ERROR
error_label = ttk.Label(frame_button, text="", foreground="red")
error_label.grid(row=6, column=0, columnspan=2, pady=5, sticky="w")

frame_text_widget = ttk.Frame(root, padding="10")
frame_text_widget.grid(row=1, column=3, sticky=(tk.W, tk.E, tk.N, tk.S))

text_widget = tk.Text(frame_text_widget, height=11, width=30)
text_widget.grid(row=0, column=0, sticky="w")

# Dupa
frame_plot_left = ttk.Frame(root, padding="10")
frame_plot_left.grid(row=0, column=0, columnspan=4, sticky=(tk.W, tk.E, tk.N, tk.S))

# Create a Matplotlib figure and a canvas to embed it in the Tkinter window
fig_left = Figure(figsize=(screen_width / 200, screen_height / 150))
ax_left = fig_left.subplots()
canvas_left = FigureCanvasTkAgg(fig_left, master=frame_plot_left)
canvas_widget = canvas_left.get_tk_widget()
canvas_widget.grid(row=0, column=0, sticky=(tk.W, tk.E, tk.N, tk.S))


##########################################################################
# RIGHT
##########################################################################

frame_simulate_r = ttk.Frame(root, padding="10")
frame_simulate_r.grid(row=1, column=4, sticky=(tk.W, tk.E, tk.N, tk.S))

simulate_button = ttk.Button(frame_simulate_r, text="Optimalize", command=optimalize)
simulate_button.grid(row=0, column=0, columnspan=2, pady=5, sticky="w")

# Create a label for displaying the selected option
label_choose_opt = ttk.Label(frame_simulate_r, text="Choose variable to optimalize")
label_choose_opt.grid(row=1, column=0, columnspan=2, pady=5, sticky="w")

# Create a StringVar to hold the selected value from the combobox
choosen_opt_variable = tk.StringVar()

# Create a combobox (dropdown menu)
options_variable_opt = ["Pressure", "Throat", "Volume", "Water content", "Dry mass", "Gas temperature"]
combobox_variable_opt = ttk.Combobox(frame_simulate_r, textvariable=choosen_opt_variable, values=options_variable_opt, state="readonly", width=7)
combobox_variable_opt.grid(row=2, column=0, columnspan=2, pady=5, sticky="w")
# combobox_variable_opt.bind("<<ComboboxSelected>>", change_gas)

# Optimalization range
label_opt_range = ttk.Label(frame_simulate_r, text="Optimalization range:")
label_opt_range.grid(row=3, column=0, columnspan=2, pady=5, sticky="w")

entry_opt_min = ttk.Entry(frame_simulate_r, width=7)
entry_opt_min.grid(row=4, column=0, sticky="w", pady=5)
entry_opt_min.insert(0, "min")  # Initialize with a default value

entry_opt_max = ttk.Entry(frame_simulate_r, width=7)
entry_opt_max.grid(row=5, column=0, sticky="w", pady=5)
entry_opt_max.insert(0, "max")  # Initialize with a default value

# Itteration number
label_opt_itteration = ttk.Label(frame_simulate_r, text="Itterations:")
label_opt_itteration.grid(row=6, column=0, columnspan=2, pady=5, sticky="w")

entry_opt_itteration = ttk.Entry(frame_simulate_r, width=7)
entry_opt_itteration.grid(row=6, column=1, sticky="w", pady=5)
entry_opt_itteration.insert(0, "1")  # Initialize with a default value

efficiency_button = ttk.Button(frame_simulate_r, text="Efficiency", command=efficiency_opt_window)
efficiency_button.grid(row=0, column=1, columnspan=2, pady=5, sticky="w")

# 2nd frame on right
frame_overall_data_right = ttk.Frame(root, padding="10")
frame_overall_data_right.grid(row=1, column=5, sticky=(tk.W, tk.E, tk.N, tk.S))

# Create a label for displaying the selected option
label_gas_r = ttk.Label(frame_overall_data_right, text="Choose a gas")
label_gas_r.grid(row=1, column=0, columnspan=2, pady=5, sticky="w")

# Create a StringVar to hold the selected value from the combobox
choosen_gas_opt = tk.StringVar(value=default_option)

# Create a combobox (dropdown menu)
options_gas_opt = ["Air", "Argon", "Helium", "Hydrogen", "Nitrogen", "CO2", "Xenon", "Custom"]
combobox_gas_opt = ttk.Combobox(frame_overall_data_right, textvariable=choosen_gas_opt, values=options, state="readonly", width=7)
combobox_gas_opt.grid(row=2, column=0, columnspan=2, pady=5, sticky="w")

label_custom_gas_info_opt = ttk.Label(frame_overall_data_right, text="Custom gas data:")
label_custom_gas_info_opt.grid(row=3, column=0, columnspan=2, pady=5, sticky="w")

label_combobox1_opt = ttk.Label(frame_overall_data_right, text="Specific heat ratio:")
label_combobox1_opt.grid(row=4, column=0, columnspan=2, pady=5, sticky="w")

entry_combobox1_opt = ttk.Entry(frame_overall_data_right, width=10)
entry_combobox1_opt.grid(row=4, column=2, pady=5)
entry_combobox1_opt.insert(0, "0")  # Initialize with a default value

label_combobox2_opt = ttk.Label(frame_overall_data_right, text="Spec. gas const[J/(kg*K)]::")
label_combobox2_opt.grid(row=5, column=0, columnspan=2, pady=5, sticky="w")

entry_combobox2_opt = ttk.Entry(frame_overall_data_right, width=10)
entry_combobox2_opt.grid(row=5, column=2, pady=5)
entry_combobox2_opt.insert(0, "0")  # Initialize with a default value

# Launch rod data
label_launch_lenght_opt = ttk.Label(frame_overall_data_right, text="Launch rod lenght[mm]:")
label_launch_lenght_opt.grid(row=6, column=0, columnspan=2, pady=5, sticky="w")

entry_launch_lenght_opt = ttk.Entry(frame_overall_data_right, width=10)
entry_launch_lenght_opt.grid(row=6, column=2, pady=5)
entry_launch_lenght_opt.insert(0, "0")  # Initialize with a default value

label_launch_diameter_opt = ttk.Label(frame_overall_data_right, text="Rod inside diameter[mm]:")
label_launch_diameter_opt.grid(row=7, column=0, columnspan=2, pady=5, sticky="w")

entry_launch_diameter_opt = ttk.Entry(frame_overall_data_right, width=10)
entry_launch_diameter_opt.grid(row=7, column=2, pady=5)
entry_launch_diameter_opt.insert(0, "0")  # Initialize with a default value



# Create and pack widgets on the right side
frame_right = ttk.Frame(root, padding="10")
frame_right.grid(row=1, column=6, sticky=(tk.W, tk.E, tk.N, tk.S))

label_0_r = ttk.Label(frame_right, text="Pressure[bar]:")
label_0_r.grid(row=0, column=0, columnspan=2, pady=5, sticky="w")

entry_0_r = ttk.Entry(frame_right, width=10)
entry_0_r.grid(row=0, column=2, pady=5)
entry_0_r.insert(0, "0")  # Initialize with a default value

label_1_r = ttk.Label(frame_right, text="Throat diameter[mm]:")
label_1_r.grid(row=1, column=0, columnspan=2, pady=5, sticky="w")

entry_1_r = ttk.Entry(frame_right, width=10)
entry_1_r.grid(row=1, column=2, pady=5)
entry_1_r.insert(0, "0")  # Initialize with a default value

label_2_r = ttk.Label(frame_right, text="Total volume[l]:")
label_2_r.grid(row=2, column=0, columnspan=2, pady=5, sticky="w")

entry_2_r = ttk.Entry(frame_right, width=10)
entry_2_r.grid(row=2, column=2, pady=5)
entry_2_r.insert(0, "0")  # Initialize with a default value

label_3_r = ttk.Label(frame_right, text="Water content[%]:")
label_3_r.grid(row=3, column=0, columnspan=2, pady=5, sticky="w")

entry_3_r = ttk.Entry(frame_right, width=10)
entry_3_r.grid(row=3, column=2, pady=5)
entry_3_r.insert(0, "0")  # Initialize with a default value

label_4_r = ttk.Label(frame_right, text="Dry mass[kg]:")
label_4_r.grid(row=4, column=0, columnspan=2, pady=5, sticky="w")

entry_4_r = ttk.Entry(frame_right, width=10)
entry_4_r.grid(row=4, column=2, pady=5)
entry_4_r.insert(0, "0")  # Initialize with a default value

label_5_r = ttk.Label(frame_right, text="Temperature[C]:")
label_5_r.grid(row=5, column=0, columnspan=2, pady=5, sticky="w")

entry_5_r = ttk.Entry(frame_right, width=10)
entry_5_r.grid(row=5, column=2, pady=5)
entry_5_r.insert(0, "0")  # Initialize with a default value

# Custom water_density
label_6_r = ttk.Label(frame_right, text="Liquid density[kg/m^3]:")
label_6_r.grid(row=6, column=0, columnspan=2, pady=5, sticky="w")

entry_6_r = ttk.Entry(frame_right, width=10)
entry_6_r.grid(row=6, column=2, pady=5)
entry_6_r.insert(0, "1000")  # Initialize with a default value

# ... (continue with other labels and entries in frame_right)

frame_button_r = ttk.Frame(root, padding="10")
frame_button_r.grid(row=1, column=7, sticky=(tk.W, tk.E, tk.N, tk.S))

# Adjusted row numbers for the following buttons in frame_button_r
plot_button_r = ttk.Button(frame_button_r, text="Plot Ic", command=plot_opt_Ic)
plot_button_r.grid(row=1, column=0, columnspan=2, pady=5, sticky="w")

plot_button_r = ttk.Button(frame_button_r, text="Plot tc", command=plot_opt_tc)
plot_button_r.grid(row=2, column=0, columnspan=2, pady=5, sticky="w")

plot_button_r = ttk.Button(frame_button_r, text="Plot delta_v", command=plot_opt_delta_v)
plot_button_r.grid(row=3, column=0, columnspan=2, pady=5, sticky="w")

plot_button_r = ttk.Button(frame_button_r, text="Plot Ist", command=plot_opt_Ist)
plot_button_r.grid(row=4, column=0, columnspan=2, pady=5, sticky="w")

# ERROR
error_label_r = ttk.Label(frame_button_r, text="", foreground="red")
error_label_r.grid(row=5, column=0, columnspan=2, pady=5, sticky="w")

# Dupa
frame_plot_right = ttk.Frame(root, padding="10")
frame_plot_right.grid(row=0, column=4, columnspan=5, sticky=(tk.W, tk.E, tk.N, tk.S))

# Create a Matplotlib figure and a canvas to embed it in the Tkinter window
fig_right = Figure(figsize=(screen_width / 200, screen_height / 150))
ax_right = fig_right.subplots()
canvas_right = FigureCanvasTkAgg(fig_right, master=frame_plot_right)
canvas_widget_right = canvas_right.get_tk_widget()
canvas_widget_right.grid(row=0, column=0, columnspan=4, sticky=(tk.W, tk.E, tk.N, tk.S))

################################################

# Run the Tkinter event loop
root.mainloop()

