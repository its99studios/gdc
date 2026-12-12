*For v2.0, the plugin uses the .gdc2 extension for dialogue scripts.*
# GDC - Godot Dialogue Compositor
![Icon is Godot but pink ;)](export/icon.svg)

GDC is a **language and runtime made for handling dialogue in Godot**. It has syntax similar to GDScript and integrates perfectly into Godot.

``` GDScript
character ExampleGuy

# 1 GDC file can contain multiple conversations for a character!
dialogue introduction:
	say "Hello there! Do you-"
	autoadvance 0.5
	# Dialogue normally waits for user input, but you can autoadvance it

	# Other characters can talk
	Player say "I'm here for a reason."

	say "Oh..."

	say "Did HE bring you here?"

	# Choices!
	choice:
		"YES. YOU KNOW WHAT YOU DID.":
			# Call signals
			event start_fight
		"...No?":
			say "...Ok!"
	
	end
```

# Selecting a Package
There are two packages of GDC: `Native` and `Mono`.

**Select `Native` for Godot using GDScript.**

**Select `Mono` for Godot projects using C#.**

# Current Support

## Backwards Compatibility

New GDC features will be backported for the past 2 major versions.

## Support Table

| Version | Current Status | End of Support | Godot Version(s) |
|---|---|---|---|
| v2 | 🟢 Newest | v5 | ^4.8-stable |
| v1 | 🟡 Backporting | v4 | 4.8.dev6 |
