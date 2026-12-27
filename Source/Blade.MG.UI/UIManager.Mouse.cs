using Blade.MG.Input;
using Blade.MG.UI.Events;
using Microsoft.Xna.Framework;

namespace Blade.MG.UI
{
    public partial class UIManager //: GameEntity
    {

        private static int MouseDoubleClickDelay = 300; // In Milliseconds
        private static int MouseDoubleClickDistance = 4; // In Pixels. The mouse can move a little between the clicks
        private static DateTime MouseDoubleClickTime = DateTime.MinValue;
        private static Point MouseDoubleClickPosition;

        // Handle Mouse Input
        // Despatch events to all windows 
        // TODO: We should probably sort windows by 'z-index' and stop despatching if the event is handled, for now, just iterate in reverse order
        private async Task HandleMouseInputAsync(UIWindow eventLockedWindow, UIComponent eventLockedControl, bool propagateEvents, GameTime gameTime)
        {
            Point point = InputManager.Mouse.Position;

            propagateEvents = true;

            if (eventLockedWindow != null)
            {
                // Nothing new is hovered while events are locked, but the mouse can still leave what it was
                // over. That can also be a control inside the locked one.
                foreach (UIComponent component in HoverIterator)
                {
                    if (component.Visible.Value != Components.Visibility.Visible ||
                        component.ParentWindow?.Visible?.Value != Components.Visibility.Visible ||
                        !component.ContainsScreenPoint(InputManager.Mouse.Position))
                    {
                        component.ParentWindow.hover.Remove(component);
                        await component.ParentWindow.RaiseHoverLeaveEventAsync(component, component.ParentWindow);
                    }
                }
            }
            else
            {
                // Check if the mouse is hovering over a control
                bool selector(UIComponent component, UIComponent parent) =>
                    (
                      component.IsHitTestVisible &&
                      component.CanHover &&
                      component.Visible.Value == Components.Visibility.Visible &&
                      component.ParentWindow?.Visible?.Value == Components.Visibility.Visible &&
                      component.ContainsScreenPoint(InputManager.Mouse.Position)
                    );

                UIComponent selected = SelectFirst(selector, true, InputManager.Mouse.Position);
                UIWindow selectedUIWindow = selected?.ParentWindow;

                // Check if the mouse has moved off of a control is was previously hovering over
                foreach (UIComponent component in HoverIterator)
                {
                    UIWindow uiWindow = component.ParentWindow;

                    if (eventLockedControl != null && eventLockedControl != component) { continue; }

                    if (selected == null || component != selected)
                    {
                        uiWindow.hover.Remove(component);
                        await uiWindow.RaiseHoverLeaveEventAsync(component, uiWindow);
                    }
                }

                if (selected != null && selectedUIWindow?.hover != null && !selectedUIWindow.hover.Contains(selected))
                {
                    await selectedUIWindow.RaiseHoverEnterEventAsync(selected, selectedUIWindow);
                    if (selected.MouseHover.Value)
                    {
                        selectedUIWindow.hover.Add(selected);
                    }
                }

            }


            // Check if user is pressing any mouse buttons
            if (InputManager.Mouse.PrimaryButton.Pressed ||
                InputManager.Mouse.MiddleButton.Pressed ||
                InputManager.Mouse.SecondaryButton.Pressed)
            {
                var uiEvent = new UIMouseDownEvent
                {
                    X = InputManager.Mouse.X,
                    Y = InputManager.Mouse.Y,

                    PrimaryButton = InputManager.Mouse.PrimaryButton,
                    MiddleButton = InputManager.Mouse.MiddleButton,
                    SecondaryButton = InputManager.Mouse.SecondaryButton
                };

                await DispatchEventAsync(eventLockedWindow, point, async (uiWindow) => { await uiWindow.HandleMouseDownEventAsync(uiWindow, uiEvent); });

                // Select first hover component
                //UIComponent hoverComponent = HoverIterator.FirstOrDefault();
                //UIWindow hoverUIWindow = hoverComponent?.ParentWindow;

                //if (hoverComponent != null)
                //{
                //    uiEvent.Handled = false;
                //    await hoverUIWindow.RaiseFocusChangedEventAsync(hoverComponent, hoverUIWindow);
                //}

                // Check if the mouse is over a control that can receive focus
                bool selector(UIComponent component, UIComponent parent) =>
                    (
                      component.IsHitTestVisible &&
                      component.CanFocus &&
                      component.Visible.Value == Components.Visibility.Visible &&
                      component.ParentWindow?.Visible?.Value == Components.Visibility.Visible &&
                      component.ContainsScreenPoint(InputManager.Mouse.Position)
                    );

                UIComponent focusComponent = SelectFirst(selector, true, InputManager.Mouse.Position);
                UIWindow focusUIWindow = focusComponent?.ParentWindow;

                if (focusComponent != null)
                {
                    uiEvent.Handled = false;
                    await focusUIWindow.RaiseFocusChangedEventAsync(focusComponent, focusUIWindow);
                }
                else
                {
                    // The click didn't land on anything that can receive focus (empty space, or
                    // a non-focusable container like a plain Panel/Grid) - previously this branch
                    // did nothing at all, so whatever was focused before stayed focused/showing
                    // its focus ring indefinitely, since only a *new* focus target ever triggered
                    // the "unfocus the old one" step below. Clicking empty space should drop
                    // focus, same as it does in any conventional UI.
                    for (int i = uiWindows.Count - 1; i >= 0; i--)
                    {
                        UIWindow ui = uiWindows.Values[i];
                        if (ui.FocusedComponent != null)
                        {
                            await ui.SetFocusAsync(null);
                        }
                    }
                }
            }

            // Check if user has released the left mouse button - Handle this separately as we also fire Click / Double Click events on the Left Button
            if (InputManager.Mouse.PrimaryButton.Released)
            {
                var uiEvent = new UIMouseUpEvent
                {
                    X = InputManager.Mouse.X,
                    Y = InputManager.Mouse.Y,

                    PrimaryButton = InputManager.Mouse.PrimaryButton,
                    MiddleButton = InputManager.Mouse.MiddleButton,
                    SecondaryButton = InputManager.Mouse.SecondaryButton,

                    ForcePropagation = eventLockedWindow != null
                };
                await DispatchEventAsync(eventLockedWindow, point, async (uiWindow) => { await uiWindow.HandleMouseUpEventAsync(uiWindow, uiEvent); });

                var uiClickEvent = new UIClickEvent { X = InputManager.Mouse.X, Y = InputManager.Mouse.Y };
                await DispatchEventAsync(eventLockedWindow, point, async (uiWindow) => { await uiWindow.HandleMouseClickEventAsync(uiWindow, uiClickEvent); });

                // Quick clicks in different places are separate clicks
                if (MouseDoubleClickTime != DateTime.MinValue && (DateTime.Now - MouseDoubleClickTime).TotalMilliseconds < MouseDoubleClickDelay &&
                    Math.Abs(point.X - MouseDoubleClickPosition.X) <= MouseDoubleClickDistance &&
                    Math.Abs(point.Y - MouseDoubleClickPosition.Y) <= MouseDoubleClickDistance)
                {
                    uiClickEvent = new UIClickEvent { X = InputManager.Mouse.X, Y = InputManager.Mouse.Y };
                    await DispatchEventAsync(eventLockedWindow, point, async (uiWindow) => { await uiWindow.HandleMouseDoubleClickEventAsync(uiWindow, uiClickEvent); });

                    MouseDoubleClickTime = DateTime.MinValue;
                }
                else
                {
                    MouseDoubleClickTime = DateTime.Now;
                    MouseDoubleClickPosition = point;
                }
            }

            // Check if user has released the right mouse button - Handle this separately as we also fire Click / Double Click events on the Right Button
            if (InputManager.Mouse.SecondaryButton.Released)
            {
                var uiEvent = new UIMouseUpEvent
                {
                    X = InputManager.Mouse.X,
                    Y = InputManager.Mouse.Y,

                    PrimaryButton = InputManager.Mouse.PrimaryButton,
                    MiddleButton = InputManager.Mouse.MiddleButton,
                    SecondaryButton = InputManager.Mouse.SecondaryButton,

                    ForcePropagation = eventLockedWindow != null
                };
                await DispatchEventAsync(eventLockedWindow, point, async (uiWindow) => { await uiWindow.HandleMouseUpEventAsync(uiWindow, uiEvent); });

                var uiClickEvent = new UIClickEvent { X = InputManager.Mouse.X, Y = InputManager.Mouse.Y };
                await DispatchEventAsync(eventLockedWindow, point, async (uiWindow) => { await uiWindow.HandleMouseRightClickEventAsync(uiWindow, uiClickEvent); });
            }

            // Check if user has released the middle mouse buttons
            if (InputManager.Mouse.MiddleButton.Released)
            {
                var uiEvent = new UIMouseUpEvent
                {
                    X = InputManager.Mouse.X,
                    Y = InputManager.Mouse.Y,

                    PrimaryButton = InputManager.Mouse.PrimaryButton,
                    MiddleButton = InputManager.Mouse.MiddleButton,
                    SecondaryButton = InputManager.Mouse.SecondaryButton,

                    ForcePropagation = eventLockedWindow != null
                };
                await DispatchEventAsync(eventLockedWindow, point, async (uiWindow) => { await uiWindow.HandleMouseUpEventAsync(uiWindow, uiEvent); });
            }

            // Handle Mouse Movement
            if (InputManager.Mouse.HasPointerMoved)
            {
                var uiEvent = new UIMouseMoveEvent
                {
                    X = InputManager.Mouse.X,
                    Y = InputManager.Mouse.Y,
                    LastX = InputManager.Mouse.PreviousMouseState.X,
                    LastY = InputManager.Mouse.PreviousMouseState.Y,
                    DeltaX = InputManager.Mouse.PositionXDelta,
                    DeltaY = InputManager.Mouse.PositionYDelta
                };

                await DispatchEventAsync(eventLockedWindow, point, async (uiWindow) => { await uiWindow.HandleMouseMoveEventAsync(uiWindow, uiEvent); });

            }

            // Handle Mouse Scroll
            int scrollVertical = InputManager.Mouse.ScrollWheelValueDelta;
            int scrollHorizontal = InputManager.Mouse.HorizontalScrollWheelValueDelta;

            if (scrollVertical != 0 || scrollHorizontal != 0)
            {
                var uiEvent = new UIMouseWheelScrollEvent
                {
                    X = InputManager.Mouse.X,
                    Y = InputManager.Mouse.Y,
                    VerticalScroll = scrollVertical,
                    HorizontalScroll = scrollHorizontal,
                    ForcePropagation = false
                };

                await DispatchEventAsync(eventLockedWindow, point, async (uiWindow) => { await uiWindow.HandleMouseWheelScrollEventAsync(uiWindow, uiEvent); });
            }

        }

        internal async Task RaiseClickEventAsync(UIWindow uiWindow, UIComponent component)
        {
            UIComponentEvents ctrl = component as UIComponentEvents;
            if (ctrl != null)
            {
                var uiEvent = new UIClickEvent { X = InputManager.Mouse.X, Y = InputManager.Mouse.Y };
                await ctrl.HandleMouseClickEventAsync(uiWindow, uiEvent);
            }
        }

        //internal async Task RaiseMouseMoveEventAsync(UIMouseMoveEvent uiEvent, UIWindow uiWindow)
        //{
        //    await uiWindow.HandleMouseMoveEventAsync(uiWindow, uiEvent);
        //}


    }
}
