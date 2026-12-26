using Blade.MG.UI.Components;
using Blade.MG.UI.Controls.Templates;
using Blade.MG.UI.Events;
using Microsoft.Xna.Framework;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;

namespace Blade.MG.UI.Controls
{
    public class TabPanel : Container
    {
        private class TabPageInternal //: ITabPage
        {
            public string Id { get; set; }
            public object DataContext { get; set; }

            public UIComponent Content { get; set; }

            public override string ToString()
            {
                return DataContext?.ToString() ?? "";
            }
        }

        /// <summary>Each tab's content and header text, for UIDocumentSerializer - tab content
        /// isn't reachable through the base Children collection (see AddChild's throw below),
        /// it lives in the private TabPageInternal list instead. [JsonIgnore] because this is a
        /// read-only view for the serializer's own special-case TabPanel handling, not a plain
        /// data member the generic property walk should also try to serialize.</summary>
        [JsonIgnore]
        public IEnumerable<(UIComponent Content, string Header)> TabPages =>
            tabPages.Select(p => (p.Content, p.DataContext?.ToString() ?? ""));

        // Not kept in DataContext: that's inherited by child controls, so a TabPanel nested in a
        // tab could end up sharing (and changing) the outer panel's list of tabs.
        private readonly List<TabPageInternal> tabPages = new();

        private static int frameID = 0;

        private StackPanel tabsStackPanel;
        private Panel contentPanel;
        private UIComponent initialPage; // Tab to select once the template is built

        public UIComponent SelectedPage { get; set; } = null;
        public UIComponent SelectedHeader { get; set; } = null;

        [JsonIgnore]
        public Type TabHeaderTemplateType { get; set; } = typeof(TabHeaderTemplate);

        public Color DividerColor { get; set; }

        private Dictionary<UIComponent, UIComponent> tabHeaderLink = new();  // Dictionary< 'Child Control', 'Tab Header'> ...

        private Dictionary<UIComponent, UIComponent> tabsToRemove = new();  // Dictionary< 'Child Control', 'Tab Header'> ...

        /// <summary>
        /// Asked before a tab is closed by the user (its "X") or via RequestCloseTabAsync, with
        /// the tab's content. Return false to keep it open, e.g. after a "Save changes?" prompt.
        /// CloseTab itself is unconditional and doesn't ask.
        /// </summary>
        [JsonIgnore]
        public Func<UIComponent, Task<bool>> OnTabClosingAsync { get; set; }

        /// <summary>
        /// Raised with the tab's content once the tab has been fully removed. The panel doesn't
        /// dispose the content (the caller may want to show it again) - do that here if it's done with.
        /// </summary>
        [JsonIgnore]
        public Action<UIComponent> OnTabClosed { get; set; }

        public TabPanel()
        {
            IsHitTestVisible = true;
            DividerColor = Theme.Outline;

            // A pure layout/chrome container, not an interactive control - unlike Panel (which
            // opts out in its own constructor), TabPanel derives from the plain Container base,
            // whose CanFocus stays at UIComponent's default of true. Left true, a click that
            // misses every real focusable control falls through UIWindow.SelectFirst's
            // post-order search to this TabPanel itself, which then has focus cascaded onto its
            // entire subtree (every control in the active tab) via HandleFocusChangedEventAsync.
            CanFocus = false;
        }

        protected override void InitTemplate()
        {
            base.InitTemplate();

            Background = Theme.Surface;

            tabsStackPanel = new StackPanel
            {
                //MinHeight = 20,
                IsHitTestVisible = true,
                HorizontalAlignment = HorizontalAlignmentType.Stretch,
                VerticalAlignment = VerticalAlignmentType.Top,
                HorizontalScrollBarVisible = ScrollBarVisibility.Hidden,
                VerticalScrollBarVisible = ScrollBarVisibility.Hidden,
                Padding = new Thickness(2, 2, 2, 2),
                Background = Theme.SecondaryContainer, //Color.DimGray,
                Parent = this
            };

            contentPanel = new Panel
            {
                IsHitTestVisible = true
                //Margin = new Thickness(0, 10, 0, 0)
            };

            //tabsStackPanel.Parent = this;
            //contentPanel.Parent = this;

            //internalChildren.Add(tabsStackPanel);
            //internalChildren.Add(contentPanel);

            AddInternalChild(tabsStackPanel);
            AddInternalChild(contentPanel);

            // Tabs added before now (e.g. by UIDocumentSerializer, which builds the whole tree
            // before attaching it to a window) had nowhere to put their header or content.
            foreach (var page in tabPages)
            {
                var tabHeader = tabHeaderLink[page.Content];
                tabsStackPanel.AddChild(tabHeader, null, page.DataContext);
            }

            if (tabPages.Count > 0)
            {
                SetActiveTab(initialPage ?? tabPages[0].Content);
                initialPage = null;
            }
        }

        public string AddTab(UIComponent content, object dataContext, bool setAsActiveTab = false, string id = null)
        {
            if (id == null)
            {
                id = Guid.NewGuid().ToString();
            }

            tabPages.Add(new TabPageInternal { Id = id, DataContext = dataContext, Content = content });


            var tabHeaderTemplate = Activator.CreateInstance(TabHeaderTemplateType) as UIComponent;
            tabHeaderTemplate.DataContext = dataContext;

            if (tabsStackPanel != null)
            {
                tabsStackPanel.AddChild(tabHeaderTemplate, null, dataContext);
            }

            // Item is of type TabPage
            tabHeaderLink.Add(content, tabHeaderTemplate);

            if (contentPanel == null)
            {
                // Not built yet - InitTemplate selects it
                if (setAsActiveTab)
                {
                    initialPage = content;
                }
            }
            else if (SelectedPage == null || setAsActiveTab)
            {
                SetActiveTab(content);
            }

            return id;
        }


        public void CloseTab(string tabId)
        {
            var tabPage = tabPages.FirstOrDefault(p => p.Id == tabId);
            if (tabPage != null)
            {
                CloseTab(tabPage.Content);
            }
        }

        /// <summary>Fire-and-forget RequestCloseTabAsync, for input handlers: a prompt can stay
        /// open for many frames, and the event dispatch that led here shouldn't stay suspended
        /// (mid-way through enumerating the headers) for that long.</summary>
        internal void RequestCloseTab(UIComponent tabPageOrHeader)
        {
            RequestCloseTabAsync(tabPageOrHeader).ContinueWith(
                t => Debug.WriteLine($"Error closing tab: {t.Exception?.InnerException}"),
                CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
        }

        /// <summary>
        /// Closes a tab (given its content or its header) unless OnTabClosingAsync vetoes it.
        /// </summary>
        /// <returns>True if the tab was closed.</returns>
        public async Task<bool> RequestCloseTabAsync(UIComponent tabPageOrHeader)
        {
            if (!TryFindTab(tabPageOrHeader, out var tabPage, out _))
            {
                return false;
            }

            if (OnTabClosingAsync != null && !await OnTabClosingAsync(tabPage))
            {
                return false;
            }

            CloseTab(tabPage);
            return true;
        }

        /// <summary>Changes the header shown for an open tab, given its content.</summary>
        public void SetTabHeader(UIComponent tabPage, object dataContext)
        {
            if (!TryFindTab(tabPage, out tabPage, out var tabHeader))
            {
                return;
            }

            var tabPageInternal = tabPages.FirstOrDefault(p => p.Content == tabPage);
            if (tabPageInternal != null)
            {
                tabPageInternal.DataContext = dataContext;
            }

            tabHeader.DataContext = dataContext;
            if (tabHeader.Parent != null)
            {
                tabHeader.ReInitTemplate(dataContext);
                tabHeader.StateHasChanged();
            }
        }

        // Accepts either a tab's content or its header. Tabs already queued for removal don't count.
        private bool TryFindTab(UIComponent tabPageOrHeader, out UIComponent tabPage, out UIComponent tabHeader)
        {
            foreach (var (page, header) in tabHeaderLink)
            {
                if ((page == tabPageOrHeader || header == tabPageOrHeader) && !tabsToRemove.ContainsKey(page))
                {
                    tabPage = page;
                    tabHeader = header;
                    return true;
                }
            }

            tabPage = null;
            tabHeader = null;
            return false;
        }

        public void CloseTab(UIComponent tabPageOrHeader)
        {
            if (!TryFindTab(tabPageOrHeader, out var tabPage, out var tabHeader))
            {
                return;
            }

            // Header removal is deferred: this can run while the headers are being enumerated.
            tabsToRemove.Add(tabPage, tabHeader);
            if (initialPage == tabPage) initialPage = null;
            tabPages.RemoveAll(p => p.Content == tabPage);

            if (SelectedPage == tabPage || SelectedHeader == tabHeader)
            {
                SelectedPage = null;
                SelectedHeader = null;

                contentPanel?.RemoveAllChildren();

                // Activate the nearest tab that's staying open - to the left first, then the right.
                var headers = tabsStackPanel?.Children;
                int index = tabsStackPanel?.IndexOfChild(tabHeader) ?? -1;
                if (index >= 0)
                {
                    var nearest = headers.Take(index).Reverse().Concat(headers.Skip(index + 1))
                        .FirstOrDefault(h => !tabsToRemove.ContainsValue(h));
                    if (nearest != null)
                    {
                        SetActiveTab(nearest);
                    }
                }
            }

            // Closing from code (not a click on a header) has no input event to flush the queue
            // afterwards, which used to leave a dead header behind until the next click.
            var uiManager = ParentWindow?.Context?.Game?.Services.GetService<UIManager>();
            if (uiManager != null)
            {
                uiManager.QueueOnMainThread(ProcessTabsActions);
            }
            else
            {
                ProcessTabsActions();
            }
        }

        // Only the selected page is attached to contentPanel, so the others need disposing here.
        public override void Dispose()
        {
            foreach (var page in tabHeaderLink.Keys)
            {
                if (page != SelectedPage && !tabsToRemove.ContainsKey(page))
                {
                    page.Dispose();
                }
            }

            base.Dispose();
        }


        public override void AddChild(UIComponent item, UIComponent parent = null, object dataContext = null)
        {
            throw new Exception("Children can't be directly added to a TabPabel, please use AddTab(...) instead.");
        }

        public override void Measure(UIContext context, ref Size availableSize, ref Layout parentMinMax)
        {
            ////-----------------
            //// Is there a better place to put this ?

            //frameID = (frameID % 2000000) + 1;

            //var pages = DataContext as IEnumerable<ITabPage>;
            //if (pages != null)
            //{
            //    int pageIndex = 0;
            //    foreach (var page in pages)
            //    {
            //        var childPage = tabsStackPanel.Children.Where(p => p?.DataContext.GetHashCode() == page.Content.DataContext.GetHashCode()).FirstOrDefault();

            //        if (childPage == null)
            //        {
            //            //childPage = new TabPage { };
            //            childPage = page.Content;
            //            AddChild(childPage, null, page);
            //        }
            //        childPage.FrameID = frameID;

            //        // Sort pages
            //        var childrenAsList = (Children as IList);
            //        var insertedIndex = childrenAsList.IndexOf(childPage);

            //        if (insertedIndex != pageIndex)
            //        {
            //            childrenAsList.Remove(childPage);
            //            childrenAsList.Insert(pageIndex, childPage);
            //        }

            //        pageIndex++;
            //    }

            //    // Remove stale children
            //    for (int i = Children.Count() - 1; i >= 0; i--)
            //    {
            //        if (Children.ElementAt(i).FrameID != frameID)
            //        {
            //            ((IList<UIComponent>)Children).RemoveAt(i);
            //        }
            //    }

            //}
            ////-----------------

            base.Measure(context, ref availableSize, ref parentMinMax);

            //foreach (var child in privateControls)
            //{
            //    child?.Measure(context, ref availableSize, ref parentMinMax);
            //}

            tabsStackPanel.Measure(context, ref availableSize, ref parentMinMax);

            if (contentPanel.Margin.Value.Top != tabsStackPanel.FinalRect.Height)
            {
                contentPanel.Margin.Value = new Thickness(0, tabsStackPanel.FinalRect.Height, 0, 0);
            }

            contentPanel.Measure(context, ref availableSize, ref parentMinMax);

        }

        public override void Arrange(UIContext context, Rectangle layoutBounds, Rectangle parentLayoutBounds)
        {
            base.Arrange(context, layoutBounds, parentLayoutBounds);

            //foreach (var child in privateControls)
            //{
            //    child?.Arrange(context, FinalContentRect, layoutBounds);
            //}

        }

        public override void RenderControl(UIContext context, Rectangle layoutBounds, Transform parentTransform)
        {
            if (Visible.Value != Visibility.Visible)
            {
                return;
            }

            var contentLayoutRect = Rectangle.Intersect(layoutBounds, FinalContentRect);

            // Render any child controls
            base.RenderControl(context, contentLayoutRect, parentTransform);


            //// Render the Tab Headers
            //foreach (var child in privateControls)
            //{
            //    child?.RenderControl(context, contentLayoutRect, parentTransform);
            //}

            // Draw the dividing line between the tab headers and tab body
            try
            {
                var spriteBatch = context.Renderer.BeginBatch(transform: parentTransform);

                Rectangle dividerRect = new Rectangle(tabsStackPanel.FinalRect.Left, tabsStackPanel.FinalRect.Bottom - 2, tabsStackPanel.FinalRect.Width, 2);
                context.Renderer.FillRect(spriteBatch, dividerRect, DividerColor, layoutBounds);
            }
            finally
            {
                context.Renderer.EndBatch();
            }

        }

        public bool IsActiveTab(UIComponent tabHeader)
        {
            if (tabHeader == null || SelectedPage == null)
            {
                return false;
            }

            return tabHeader == SelectedHeader;
        }

        public void SetActiveTab(string tabId)
        {
            var tabPage = tabPages.FirstOrDefault(p => p.Id == tabId);
            if (tabPage != null)
            {
                SetActiveTab(tabPage.Content);
            }
        }

        public void SetActiveTab(UIComponent tabPage)
        {
            UIComponent oldHeader = null;
            UIComponent newHeader = null;


            oldHeader = SelectedHeader;


            newHeader = null;

            if (tabPage == null || contentPanel == null)
            {
                SelectedPage = null;
                SelectedHeader = null;
            }
            else
            {
                contentPanel.RemoveAllChildren();

                // Check if we've been passed a Tab Page 
                if (tabHeaderLink.TryGetValue(tabPage, out newHeader))
                {
                }
                else
                {
                    // We might have been passed a Tab Header
                    var tabKvp = tabHeaderLink.Where(kvp => kvp.Value == tabPage).FirstOrDefault();
                    if (tabKvp.Value == tabPage)
                    {
                        tabPage = tabKvp.Key;
                        newHeader = tabKvp.Value;
                    }
                }

                // Select the Tab Page
                SelectedPage = tabPage;
                SelectedHeader = newHeader;

                contentPanel.AddChild(tabPage, null, tabPage?.DataContext);
            }


            oldHeader?.StateHasChanged();
            newHeader?.StateHasChanged();

        }

        private void ProcessTabsActions()
        {
            // Remove tabs queued for removal
            if (tabsToRemove.Count > 0)
            {
                var removed = tabsToRemove.ToArray();
                tabsToRemove.Clear();

                foreach (var (tabPage, tabHeader) in removed)
                {
                    tabsStackPanel?.RemoveChild(tabHeader); // Remove Header from Header Stack Panel
                    tabHeaderLink.Remove(tabPage);
                    tabHeader.Dispose();
                }

                foreach (var (tabPage, _) in removed)
                {
                    OnTabClosed?.Invoke(tabPage);
                }
            }
        }

        // Tab-header selection now lives in ActivateAsync (see TabHeaderTemplate), reached via
        // normal propagation (tabsStackPanel is an internal child - see InitTemplate - so the
        // default HandleMouseClickEventAsync body already walks into it and each header) rather
        // than this manually looping over tabsStackPanel.Children and forwarding the click
        // itself. That lets tab switching work uniformly for mouse, touch, gamepad, and keyboard
        // instead of only mouse.
        public override async Task ActivateAsync(UIWindow uiWindow, UIClickEvent uiEvent)
        {
            await base.ActivateAsync(uiWindow, uiEvent);

            ProcessTabsActions();

            // Prevent the click from propagating outside the TabPanel
            uiEvent.Handled = true;
        }

        public override async Task HandleMouseDoubleClickEventAsync(UIWindow uiWindow, UIClickEvent uiEvent)
        {

            // Handle double click event on Tab Headers
            foreach (var item in tabsStackPanel.Children)
            {
                if (item != null && (item.FinalContentRect.Contains(uiEvent.X, uiEvent.Y) || uiEvent.ForcePropagation))
                {
                    await item.HandleMouseDoubleClickEventAsync(uiWindow, uiEvent);

                    if (!uiEvent.Handled)
                    {
                        SetActiveTab(item);
                    }
                }
            }

            ProcessTabsActions();

            await base.HandleMouseDoubleClickEventAsync(uiWindow, uiEvent);

            // Prevent Click Event for propogating outside the TabPanel
            uiEvent.Handled = true;
        }

        public override async Task HandleMouseRightClickEventAsync(UIWindow uiWindow, UIClickEvent uiEvent)
        {

            // Handle right click event on Tab Headers
            foreach (var item in tabsStackPanel.Children)
            {
                if (item != null && (item.FinalContentRect.Contains(uiEvent.X, uiEvent.Y) || uiEvent.ForcePropagation))
                {
                    await item.HandleMouseRightClickEventAsync(uiWindow, uiEvent);

                    if (!uiEvent.Handled)
                    {
                        SetActiveTab(item);
                    }
                }
            }

            ProcessTabsActions();

            await base.HandleMouseRightClickEventAsync(uiWindow, uiEvent);

            // Prevent Click Event for propogating outside the TabPanel
            uiEvent.Handled = true;
        }

        public override async Task HandleMouseDownEventAsync(UIWindow uiWindow, UIMouseDownEvent uiEvent)
        {

            // Handle mouse down event on Tab Headers
            foreach (var item in tabsStackPanel.Children)
            {
                if (item != null && (item.FinalContentRect.Contains(uiEvent.X, uiEvent.Y) || uiEvent.ForcePropagation))
                {
                    await item.HandleMouseDownEventAsync(uiWindow, uiEvent);

                    if (!uiEvent.Handled)
                    {
                        SetActiveTab(item);
                    }
                }
            }

            ProcessTabsActions();

            await base.HandleMouseDownEventAsync(uiWindow, uiEvent);

            // Prevent Click Event for propogating outside the TabPanel
            uiEvent.Handled = true;
        }

        public override async Task HandleMouseUpEventAsync(UIWindow uiWindow, UIMouseUpEvent uiEvent)
        {

            // Handle mouse up event on Tab Headers
            foreach (var item in tabsStackPanel.Children)
            {
                if (item != null && (item.FinalContentRect.Contains(uiEvent.X, uiEvent.Y) || uiEvent.ForcePropagation))
                {
                    await item.HandleMouseUpEventAsync(uiWindow, uiEvent);

                    if (!uiEvent.Handled)
                    {
                        SetActiveTab(item);
                    }
                }
            }

            ProcessTabsActions();

            await base.HandleMouseUpEventAsync(uiWindow, uiEvent);

            // Prevent Click Event for propogating outside the TabPanel
            uiEvent.Handled = true;
        }

        public override async Task HandleMouseWheelScrollEventAsync(UIWindow uiWindow, UIMouseWheelScrollEvent uiEvent)
        {

            // Handle mouse wheel scroll event on Tab Headers
            foreach (var item in tabsStackPanel.Children)
            {
                if (item != null && (item.FinalContentRect.Contains(uiEvent.X, uiEvent.Y) || uiEvent.ForcePropagation))
                {
                    await item.HandleMouseWheelScrollEventAsync(uiWindow, uiEvent);

                    if (!uiEvent.Handled)
                    {
                        SetActiveTab(item);
                    }
                }
            }

            ProcessTabsActions();

            await base.HandleMouseWheelScrollEventAsync(uiWindow, uiEvent);

            // Prevent Click Event for propogating outside the TabPanel
            uiEvent.Handled = true;
        }

    }
}
