# CUShock
PiShock integration for Casualties: Unknown

## Features
- Triggers configurable shocks on:
	- pain increase
	- pain sustained (constant shocks while your expie is in pain)
	- defibrillation
	- death
 - Can use either the web or serial API

## Disclaimer
Use at your own risk. Follow the manufacturer's safety instructions.

## Usage
You will need to edit the configuration file to select your shocker.
The config file will be generated after the game is run with the mod installed for the first time. 

First, you must set the "Shocker ID" for the shocker you wish to receive shocks. 
This can be determined from the PiShock control screen and clicking on the gears icon.

Second, you must select the API Mode, either "serial" or "web". 

### Serial
The Serial API has practically no latency, but can only connect to shockers connected to hubs, connected to this computer.

By default, the mod will attempt to automatically find the correct serial port to connect to the hub. However, you can manually override this by specifying a value for "Port Name" instead of the value "auto".

On Windows, port names can be determined using the "Device Manager", under "Ports (COM & LPT)".

Select a device by double clicking it, go to the "Details" tab and change the property drop down to "Hardware Ids".

If the device is the hub, the value should include something like "VID_1A86" and either "PID_7523" or "PID_55D4".

The port name will be in the parentheses, and should be in the format COM#, with some number in place of #.

If you're not on Windows, you'll have to figure this out on your own.

Once you have set the port name, you will need to restart the game to take effect.

### Web
The Web API can trigger shocks on any network connected shocker, but has a few seconds of latency. 

To use the Web API, you must specify the "Web API Key".

If you don't already have one to use, you can create one on the PiShock account page.

## Configuration
In addition to the necessary configurations mentioned above, you can also configure:
 - intensity and duration of shocks triggered on defibrillation and death
 - duration of shocks triggered by each source
 - minimum and maximum intensity of shocks triggered by pain increase/sustained
 - minimum and maximum thresholds to trigger pain increase/sustained shocks
 - toggling of shocks triggering while unconscious, and a multiplier if enabled
 - toggling of cumulative shock intensity, meaning intensity will stack from multiple sources
