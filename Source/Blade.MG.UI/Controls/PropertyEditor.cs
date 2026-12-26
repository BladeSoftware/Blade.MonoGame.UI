using Blade.MG.UI.Components;
using Blade.MG.UI.Controls;
using Blade.MG.UI.Events;
using Microsoft.Xna.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace Blade.MG.UI.Controls
{
    public class PropertyEditor : Panel
    {
        private StackPanel stackPanel;
        private Grid grid;
        private TextBox searchBox;
        private object targetObject;
        private List<PropertyInfo> properties = new();

        public object TargetObject
        {
            get => targetObject;
            set
            {
                targetObject = value;

                if (grid != null)
                {
                    RefreshProperties();
                }
            }
        }

        // When set, the inspector also shows the target's Grid-attached placement (Column/Row/
        // ColumnSpan/RowSpan) - state that lives on the parent Grid, not as a property on the
        // target itself (see Grid.GetColumn/SetColumn etc.), so it can't be reached by the
        // reflected-properties walk below. Left null for a target editor with no Grid parent.
        public Grid GridParent { get; set; }

        /// <summary>
        /// Raised after an edit made in this inspector actually changed a value on the target
        /// (e.g. so a designer can flag its document as modified).
        /// </summary>
        public Action OnTargetEdited { get; set; }

        public PropertyEditor()
        {
        }

        protected override void InitTemplate()
        {
            base.InitTemplate();


            RemoveAllChildren();


            stackPanel = new StackPanel
            {
                Name = "PropertyEditor_StackPanel",
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignmentType.Stretch,
                VerticalAlignment = VerticalAlignmentType.Stretch,

                // Hidden meant a long property list (more rows than fit the panel's own
                // height) had no way to scroll down to the rest - Auto shows a scrollbar
                // only when the content actually overflows.
                HorizontalScrollBarVisible = ScrollBarVisibility.Hidden,
                VerticalScrollBarVisible = ScrollBarVisibility.Auto,


                //Width = 600,+-*
                //Height = 400,
                StretchLastChild = false
            };

            AddChild(stackPanel);

            // Search box at the top
            searchBox = new TextBox
            {
                HelperText = "Search properties...",
                Margin = new Thickness(0, 0, 0, 8),
                Height = 30,
                HorizontalAlignment = HorizontalAlignmentType.Stretch,
            };
            stackPanel.AddChild(searchBox);

            // Text now raises Changed (Binding<T>.Value setter, equality-checked so no-op
            // writes don't fire) - subscribe directly instead of diffing per-frame in Arrange.
            // Safe to subscribe once here: searchBox.Text is only ever mutated via .Value =
            // (TextEntryControl's keystroke/paste handlers), never wholesale replaced after
            // this constructor-time assignment.
            searchBox.Text.Changed += RefreshProperties;


            grid = new Grid
            {
                Name = "PropertyEditor_Grid",
                Margin = new Thickness(4),
                Padding = new Thickness(4),
                HorizontalAlignment = HorizontalAlignmentType.Stretch,
                VerticalAlignment = VerticalAlignmentType.Top,

                //Background = Color.HotPink,

            };

            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(GridUnitType.Star, 1f) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(GridUnitType.Star, 1f) });

            // Testing
            //grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(GridUnitType.Pixel, 30) });
            //grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(GridUnitType.Pixel, 30) });
            //grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(GridUnitType.Pixel, 30) });

            stackPanel.AddChild(grid);


            //grid.AddChild(new Panel
            //{
            //    Background = Color.AliceBlue,
            //}, 0, 0);

            //grid.AddChild(new Panel
            //{
            //    Background = Color.CornflowerBlue,
            //}, 1, 0);

            //grid.AddChild(new Panel
            //{
            //    Background = Color.YellowGreen,
            //}, 0, 1);

            //grid.AddChild(new Panel
            //{
            //    Background = Color.Orange,
            //}, 1, 1);



            // Initial refresh
            RefreshProperties();

        }

        private void RefreshProperties()
        {
            //grid.Children.Clear();
            grid.RemoveAllChildren();

            if (targetObject == null)
            {
                return;
            }

            string filter = searchBox.Text?.Value.ToLowerInvariant() ?? "";

            properties = targetObject.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite)
                .Where(p => p.GetCustomAttribute<DesignerPropertyAttribute>() != null)
                .Where(p => string.IsNullOrEmpty(filter) || p.Name.ToLowerInvariant().Contains(filter))
                .ToList();

            int row = 0;
            grid.RowDefinitions.Clear();

            if (GridParent != null && targetObject is UIComponent gridChild && string.IsNullOrEmpty(filter))
            {
                AddGridPlacementRows(gridChild, ref row);
            }

            foreach (var prop in properties)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(GridUnitType.Auto) });

                var label = new PropertyLabelCell
                {
                    Text = prop.Name,
                    Margin = new Thickness(0, 2)
                };
                grid.AddChild(label, 0, row);

                UIComponent editor = CreateEditor(prop, targetObject);
                grid.AddChild(editor, 1, row);

                // Keeps the label highlighted for as long as its own value editor holds focus,
                // not just while the mouse happens to be over the label itself - see
                // PropertyLabelCell's own comment.
                editor.HasFocus.Changed += () => label.SetEditorFocused(editor.HasFocus.Value);

                row++;
            }
        }

        // Grid.GetColumn/SetColumn etc. are attached state keyed by child instance, not a
        // property on the child - so these 4 rows are built by hand instead of going through
        // the reflected-properties loop above.
        private void AddGridPlacementRows(UIComponent gridChild, ref int row)
        {
            AddGridPlacementRow("Grid Column", () => GridParent.GetColumn(gridChild), v => GridParent.SetColumn(gridChild, v), ref row);
            AddGridPlacementRow("Grid Row", () => GridParent.GetRow(gridChild), v => GridParent.SetRow(gridChild, v), ref row);
            AddGridPlacementRow("Grid Column Span", () => GridParent.GetColumnSpan(gridChild), v => GridParent.SetColumnSpan(gridChild, v), ref row);
            AddGridPlacementRow("Grid Row Span", () => GridParent.GetRowSpan(gridChild), v => GridParent.SetRowSpan(gridChild, v), ref row);
        }

        private void AddGridPlacementRow(string label, Func<int> getValue, Action<int> setValue, ref int row)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(GridUnitType.Auto) });

            var labelCell = new PropertyLabelCell { Text = label, Margin = new Thickness(0, 2) };
            grid.AddChild(labelCell, 0, row);

            UIComponent editor = CreateTextEditor(getValue().ToString(), newText =>
            {
                if (!int.TryParse(newText, out int parsed)) return false;
                if (parsed != getValue())
                {
                    setValue(parsed);
                    OnTargetEdited?.Invoke();
                }
                return true;
            });
            grid.AddChild(editor, 1, row);

            editor.HasFocus.Changed += () => labelCell.SetEditorFocused(editor.HasFocus.Value);

            row++;
        }

        private UIComponent CreateEditor(PropertyInfo prop, object obj)
        {
            // prop has already passed the [DesignerProperty] filter in RefreshProperties (i.e.
            // it's already been decided that this property SHOULD show) - isBinding only decides
            // HOW to read/write its value from here on (through Binding<T>.Value or directly).
            Type propertyType = prop.PropertyType;
            bool isBinding = propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(Binding<>);
            Type valueType = isBinding ? propertyType.GetGenericArguments()[0] : propertyType;

            object CurrentValue()
            {
                object propertyValue = prop.GetValue(obj);
                if (!isBinding)
                {
                    return propertyValue;
                }

                return propertyValue == null ? null : GetBindingValueProperty(propertyValue.GetType()).GetValue(propertyValue);
            }

            void ApplyValue(object newValue)
            {
                bool changed = !Equals(CurrentValue(), newValue);

                WriteValue(newValue);

                if (changed)
                {
                    OnTargetEdited?.Invoke();
                }
            }

            void WriteValue(object newValue)
            {
                if (!isBinding)
                {
                    prop.SetValue(obj, newValue);
                    return;
                }

                object bindingInstance = prop.GetValue(obj);
                if (bindingInstance == null)
                {
                    bindingInstance = Activator.CreateInstance(propertyType);
                    prop.SetValue(obj, bindingInstance);
                }

                GetBindingValueProperty(bindingInstance.GetType()).SetValue(bindingInstance, newValue);
            }

            object value = CurrentValue();

            if (valueType == typeof(bool))
            {
                var checkBox = new CheckBox
                {
                    IsChecked = value as bool? ?? false
                };

                checkBox.OnValueChanged = isChecked => ApplyValue(isChecked ?? false);

                return checkBox;
            }
            else if (valueType.IsEnum)
            {
                var comboBox = new ComboBox
                {
                    ItemsSource = Enum.GetNames(valueType).ToList(),
                    SelectedItem = value?.ToString()
                };

                comboBox.OnSelectionChanged = (selectedItem) =>
                {
                    if (selectedItem != null)
                    {
                        ApplyValue(Enum.Parse(valueType, selectedItem.ToString()));
                    }
                };

                return comboBox;
            }
            else if (valueType == typeof(string))
            {
                return CreateTextEditor(value as string ?? "", newText => { ApplyValue(newText); return true; });
            }
            else if (valueType == typeof(int))
            {
                return CreateTextEditor(value?.ToString() ?? "0", newText =>
                {
                    if (!int.TryParse(newText, out int parsed)) return false;
                    ApplyValue(parsed);
                    return true;
                });
            }
            else if (valueType == typeof(float))
            {
                return CreateTextEditor(value?.ToString() ?? "0", newText =>
                {
                    if (!float.TryParse(newText, out float parsed)) return false;
                    ApplyValue(parsed);
                    return true;
                });
            }
            else if (valueType == typeof(double))
            {
                return CreateTextEditor(value?.ToString() ?? "0", newText =>
                {
                    if (!double.TryParse(newText, out double parsed)) return false;
                    ApplyValue(parsed);
                    return true;
                });
            }
            else if (valueType == typeof(Length))
            {
                // Caught broadly (not just FormatException) because this runs once per frame
                // while the user is mid-edit (e.g. typing "12" then "12,") - an uncaught
                // exception here would crash the whole render loop on a single bad keystroke.
                return CreateTextEditor(value?.ToString() ?? "", newText =>
                {
                    try { ApplyValue(Length.FromString(newText)); return true; } catch { return false; }
                });
            }
            else if (valueType == typeof(Thickness))
            {
                return CreateTextEditor(value?.ToString() ?? "", newText =>
                {
                    try { ApplyValue(Thickness.FromString(newText)); return true; } catch { return false; }
                });
            }
            else if (valueType == typeof(Color))
            {
                string hex = value is Color color ? ColorHelper.ToHexColor(color) : "#000000FF";
                return CreateTextEditor(hex, newText =>
                {
                    try { ApplyValue(ColorHelper.FromString(newText)); return true; } catch { return false; }
                });
            }
            else
            {
                var label = new Label
                {
                    Text = value?.ToString() ?? "(not editable)"
                };
                return label;
            }
        }

        // Commits the field's text only when focus leaves it, not on every keystroke -
        // TextEntryControl.HandleKeyAsync already makes a single-line TextBox give up focus on
        // Enter (see its own comment: "Enter commits the edit the same way clicking away does"),
        // so OnFocusChanged(Focused: false) alone covers both Enter and tabbing/clicking away;
        // no separate key handling is needed here. tryApply returns false for text that doesn't
        // parse (e.g. a typo like "#ZZZZZZ"), in which case the field snaps back to the last
        // value that did apply, so an invalid edit doesn't just sit there with no feedback that
        // it was never accepted.
        private UIComponent CreateTextEditor(string initialText, Func<string, bool> tryApply)
        {
            var textBox = new TextBox { Text = initialText };
            string lastValidText = initialText;

            textBox.OnFocusChanged = (sender, uiEvent) =>
            {
                if (uiEvent.Focused)
                {
                    return;
                }

                string currentText = textBox.Text?.Value;
                if (currentText == lastValidText)
                {
                    return;
                }

                if (tryApply(currentText))
                {
                    lastValidText = currentText;
                }
                else
                {
                    textBox.Text.Value = lastValidText;
                }
            };

            return textBox;
        }

        private static PropertyInfo GetBindingValueProperty(Type bindingInstanceType)
        {
            return bindingInstanceType.GetProperty("Value");
        }

        // Highlights a property row's name label on hover, or for as long as the row's own
        // value editor holds focus (so the label stays highlighted while actively editing that
        // property, not just while the mouse happens to be over the label text itself - see the
        // editor.HasFocus.Changed subscription at both AddChild call sites above). Uses a
        // translucent Material-style "state layer" overlay on top of Label's own Background
        // (the same pattern as TextBoxTemplate's Filled-variant hover treatment) rather than
        // swapping to a solid theme container color - stays subtle regardless of which two
        // theme colors a given palette happens to pick, and doesn't depend on them being
        // sufficiently distinct from each other (see the Light/Crimson button-hover-contrast
        // issue this same session).
        private class PropertyLabelCell : Label
        {
            private bool editorFocused;

            public PropertyLabelCell()
            {
                IsHitTestVisible = true;
            }

            public void SetEditorFocused(bool focused)
            {
                if (editorFocused == focused)
                {
                    return;
                }

                editorFocused = focused;
                StateHasChanged();
            }

            public override async Task HandleHoverChangedAsync(UIWindow uiWindow, UIHoverChangedEvent uiEvent)
            {
                await base.HandleHoverChangedAsync(uiWindow, uiEvent);
                StateHasChanged();
            }

            protected override void HandleStateChange()
            {
                Color highlight = editorFocused
                    ? new Color(Theme.Primary, 0.10f)
                    : MouseHover.Value
                        ? new Color(Theme.OnSurface, 0.06f)
                        : Color.Transparent;

                ApplyThemedValueAnimated(this, Background, nameof(Background), highlight);
            }
        }
    }
}
