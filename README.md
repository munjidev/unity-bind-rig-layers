# Rig Binder script for Unity Animation Rigging constraints

A C# script for rebinding Animation Rigging constraint layer data at runtime.

## Overview

The script allows rebinding Animation Rigging constraint data regardless of hierarchy relationship between the main Rig Builder component and any other Animation Rigging constraints in the hierarchy, allowing use of rig constraints to be added separately from the Rig Builder (i.e. generic characters with swappable child rigs).

To use it, attach the BindRigLayers.cs script to the GameObject that holds the Rig Builder component. Transform data for found children rig constraints will automatically rebind after the specified bind delay, just ensure the rig is instantiated before the delay. Otherwise, adjust it to your needs, or modify the script to rely on external events instead.
