using System;
using System.Linq;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// Controller and keyboard navigation (ADR 0033, 0043). Every button can take focus; the focus ring only shows once the
/// player uses a controller or the keyboard, and hides again on mouse or touch input, so pointer play looks unchanged.
/// </summary>
public static class Controller
{
    /// <summary>True while the player is navigating with a controller or the keyboard.</summary>
    public static bool Active { get; private set; }

    /// <summary>Raised when <see cref="Active"/> changes.</summary>
    public static event Action? ModeChanged;

    /// <summary>
    /// Godot's default UI actions have no controller button for accept or cancel: map A (bottom face button) to
    /// <c>ui_accept</c> and B (right face button) to <c>ui_cancel</c>. Call once at startup.
    /// </summary>
    public static void MapButtons()
    {
        AddButton("ui_accept", JoyButton.A);
        AddButton("ui_cancel", JoyButton.B);
    }

    private static void AddButton(string action, JoyButton button)
    {
        if (!InputMap.ActionGetEvents(action).Any(e => e is InputEventJoypadButton pad && pad.ButtonIndex == button))
        {
            InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = button, Device = -1 });
        }
    }

    /// <summary>Notes which kind of input the player last used. Call with every input event.</summary>
    public static void Observe(InputEvent e)
    {
        var active = e switch
        {
            InputEventJoypadButton { Pressed: true } => true,
            InputEventJoypadMotion motion when Math.Abs(motion.AxisValue) > 0.5f => true,
            InputEventKey { Pressed: true } => true,
            InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true } => false,
            _ => Active,
        };

        if (active != Active)
        {
            Active = active;
            ModeChanged?.Invoke();
        }
    }

    /// <summary>Switches to controller mode without input (the <c>--pad</c> preview flag).</summary>
    public static void Activate()
    {
        if (!Active)
        {
            Active = true;
            ModeChanged?.Invoke();
        }
    }

    /// <summary>Gives focus to the first enabled, visible, focusable control under <paramref name="root"/>.</summary>
    public static bool FocusFirst(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is Control { Visible: false })
            {
                continue;
            }

            if (child is Control { FocusMode: Control.FocusModeEnum.All } control && control is not BaseButton { Disabled: true })
            {
                control.GrabFocus();
                return true;
            }

            if (FocusFirst(child))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gives focus to <paramref name="preferred"/> if it can take it, otherwise to the first focusable control under <paramref name="fallback"/>.</summary>
    public static void Focus(Control? preferred, Node fallback)
    {
        if (preferred is { Visible: true } && preferred.IsVisibleInTree() && preferred is not BaseButton { Disabled: true })
        {
            preferred.GrabFocus();
        }
        else
        {
            FocusFirst(fallback);
        }
    }
}
