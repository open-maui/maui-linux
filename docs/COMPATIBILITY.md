# OpenMaui Linux compatibility scorecard

Generated 2026-10-18 by `tools/Scorecard` from 2955 executed tests (2955 passed, 1 skipped) in 2 result file(s). Coverage is computed, not asserted: an item is covered only when at least one mapped test exists and every mapped test passed. The categories mirror the table Microsoft publishes for its maui-labs GTK4 backend so the two can be compared row for row.

## Implementation parity

| Category | Coverage | Items | Tests | Notes |
|----------|----------|-------|-------|-------|
| Core Infrastructure | 100% | 4/4 | 136 | Dispatcher, handler factory, rendering pipeline (raster and GPU targets) |
| Pages | 100% | 5/5 | 75 | ContentPage, NavigationPage, TabbedPage, FlyoutPage, Shell |
| Layouts | 100% | 8/8 | 71 | StackLayout, Grid, FlexLayout, AbsoluteLayout, ScrollView, ContentView, Border, Frame |
| Basic Controls | 100% | 14/14 | 143 | All 14 standard controls |
| Input Controls | 100% | 4/4 | 35 | Picker, DatePicker, TimePicker, SearchBar |
| Collection Controls | 100% | 7/7 | 131 | CollectionView, ListView, TableView, CarouselView, SwipeView, RefreshView, IndicatorView |
| Navigation & Routing | 100% | 4/4 | 30 | Push/pop, modal navigation, Shell routes, query parameters |
| Alerts & Dialogs | 100% | 4/4 | 40 | DisplayAlert, DisplayActionSheet, DisplayPromptAsync, modal pages |
| Gesture Recognizers | 100% | 6/6 | 85 | Tap, Pan, Pinch, Swipe, Pointer, Drag/Drop |
| Graphics & Shapes | 100% | 7/7 | 35 | GraphicsView + all 6 shape types |
| Font Management | 100% | 4/4 | 44 | Registrar, manager, FontImageSource, named sizes, fallback |
| WebView | 100% | 4/4 | 95 | URL, HTML, JavaScript, navigation events (WPE WebKit) |
| Animations | 100% | 3/3 | 48 | ViewExtensions, Animation class, ticker |
| VisualStateManager | 100% | 3/3 | 16 | Visual states, triggers, behaviors |
| ControlTemplate | 100% | 2/2 | 7 | ContentPresenter, TemplatedView |
| Base View Properties | 100% | 5/5 | 66 | Opacity, visibility, transforms, shadow, clip, automation |
| FormattedText | 100% | 3/3 | 29 | Span properties, decorations, fonts, span gestures |
| MenuBar | 100% | 2/2 | 45 | MenuBarItem, MenuFlyoutItem, submenus, separators, accelerators, context menus |
| Essentials | 100% | 36/36 | 146 | 36 services; motion and environment sensors read the kernel's devices where the hardware exists and report IsSupported=false otherwise |

**Overall: 125/125 items covered (100%).**

## Third-party libraries

Popular MAUI libraries consumed unchanged from NuGet (their newest generic asset: net10.0 for libraries not yet built for .NET 11) in their documented registration, hosted headlessly by tests/Compat. A library runs unmodified when every mapped behavioural test passes; skipped tests carry the incompatibility reason.

**12 of 12 libraries run unmodified (100%).** Libraries marked Not evaluated are listed with the reason and are not counted.

| Library | Version | Status | Tests passed | Backing tests | Notes |
|---------|---------|--------|--------------|---------------|-------|
| CommunityToolkit.Maui | 17.0.0 | Runs unmodified | 43/43 | `CommunityToolkitMauiCompatTests`, `CommunityToolkitPlatformFeatureTests` | Behaviors (TouchBehavior/ImageTouchBehavior states and commands), converters, Popup, Expander, AvatarView, DrawingView (image export, line adapters), SemanticOrderView. Toast/Snackbar are desktop notifications and Badge a launcher badge, as on Windows; SpeechToText reports no recognizer. DrawingView needed an OpenMaui handler; AvatarView needed the Label vertical-alignment fix. |
| CommunityToolkit.Maui.MediaElement | 12.0.0 | Runs unmodified | 6/6 | `MediaElementCompatTests` | Through OpenMaui.Controls.Linux.MediaElement (GStreamer); UseLinuxMediaElement() after the toolkit call. |
| CommunityToolkit.Mvvm | 8.4.2 | Runs unmodified | 5/5 | `CommunityToolkitMvvmCompatTests` | Source-generated properties and commands bound to Skia views; messenger. |
| SkiaSharp.Views.Maui.Controls | 4.157.0 | Runs unmodified | 5/5 | `SkiaSharpViewsCompatTests` | SKCanvasView/SKGLView paint, invalidate and touch; UseSkiaSharp() chained after UseLinux() does not displace OpenMaui's handlers. |
| LiveCharts2 (LiveChartsCore.SkiaSharpView.Maui) | 2.0.5 | Runs unmodified | 3/3 | `LiveChartsCompatTests` | Cartesian and pie charts render and redraw on data changes (built against SkiaSharp 3, runs on 4). Needed the AbsoluteLayout initial-children fix. Pointer interaction is a no-op in the library's generic build. |
| Microsoft.Maui.Controls.Maps | 11.0.20 | Runs unmodified | 8/8 | `MauiMapsCompatTests` | Through OpenMaui.Controls.Linux.Maps; UseMauiMaps().UseLinuxMaps(). |
| ReactiveUI.Maui | 27.0.1 | Runs unmodified | 3/3 | `ReactiveUiCompatTests` | ReactiveContentPage activation, Bind/OneWayBind/BindCommand. |
| Prism.DryIoc.Maui | 9.0.537 | Runs unmodified | 2/2 | `PrismCompatTests` | net8.0 asset. Startup window via IWindowCreator, auto-wired view models, URI navigation with parameters. Needed the startup ActivationState fix. |
| Microsoft.Extensions.DependencyInjection page resolution | 11.0 | Runs unmodified | 2/2 | `DependencyInjectionCompatTests` | Constructor-injected root page; Shell content and routed pages from the container. |
| FFImageLoading.Maui | 1.3.2 | Runs unmodified | 12/12 | `FFImageLoadingCompatTests` | Through OpenMaui.Controls.Linux.FFImageLoading: UseLinuxFFImageLoading() after UseFFImageLoading(). Its net8.0/net9.0 generic build has no image service, decoder or CachedImage handler; the bridge supplies them on Skia: file, app-resource, stream and data-URL sources, the memory cache, downsampling, transformations, EXIF orientation, animated GIFs, the error placeholder and GetImageAsPngAsync. |
| MarketAlly.Mopups (Mopups fork) | 3.0.13 | Runs unmodified | 8/8 | `MarketAllyMopupsCompatTests` | Generic net10.0 asset, ConfigureMopups() and MopupService. Popups are window layers (no modal navigation, no Disappearing on the page beneath); default scale animation; background click with CloseWhenBackgroundIsClicked on and off; BackgroundInputTransparent; PopAllAsync. Needs 3.0.13 or later: 3.0.12 always used modal pages. Needed the dimmed-backdrop click fix. |
| Syncfusion .NET MAUI (Core, ListView, TabView, Charts, Inputs, Popup, Carousel, Rotator, SignaturePad, Scheduler, DataGrid, ImageEditor, PullToRefresh, Toolbar) | 35.2.12 | Runs unmodified | 185/185 | `SyncfusionButtonClickTests`, `SyncfusionButtonFlyoutTests`, `SyncfusionButtonPressedStateTests`, `SyncfusionChartsCompatTests`, `SyncfusionChipGroupRowTests`, `SyncfusionComboMeasureTests`, `SyncfusionComboOffsetTests`, `SyncfusionCompatTests`, `SyncfusionControlParityTests`, `SyncfusionDataGridTests`, `SyncfusionImageEditorTests`, `SyncfusionInputCompatTests`, `SyncfusionInputsCompatTests`, `SyncfusionListAutoFitTests`, `SyncfusionListChainRowTests`, `SyncfusionListEffectTests`, `SyncfusionListSpanningPillTests`, `SyncfusionListStickyHeaderTests`, `SyncfusionNarrowTextTests`, `SyncfusionNativeViewCompatTests`, `SyncfusionPdfToImageConverterTests`, `SyncfusionPopupCompatTests`, `SyncfusionPullToRefreshTests`, `SyncfusionSchedulerMouseTests`, `SyncfusionSchedulerResourceViewTests`, `SyncfusionStampViewTests`, `SyncfusionTabInputTests`, `SyncfusionTextEntryParityTests`, `SyncfusionToolbarTests` | Through OpenMaui.Controls.Linux.Syncfusion: UseLinuxSyncfusion() in place of ConfigureSyncfusionCore(). Its generic net10.0 build ships stub handlers; the bridge supplies layout, drawing, text, input, the native-view controls, drop-downs, the popup overlay, SfDataGrid's and SfScheduler's desktop mouse and keyboard handling, SfScheduler's desktop resource view, SfToolbar's hover and keyboard, and SfImageEditor's image editing. Apps register their own license key. |
| Telerik UI for .NET MAUI | 15.0.0 | Not evaluated | 0/0 | - | License gate: depends on Telerik.Licensing, which requires a license key from a Telerik account (no key-free trial package on nuget.org). |

## Detail

### Core Infrastructure

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| Dispatcher | Covered | 7 | `LinuxDispatcherTests` |
| Handler factory | Covered | 30 | `HandlerRegistryTests` |
| Rendering pipeline | Covered | 34 | `RenderContextPropagationTests`, `RenderTargetTests`, `TextRenderingHelperTests` |
| Golden rendering at 1.0x-2.0x | Covered | 65 | `GoldenSceneTests` |

### Pages

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| ContentPage | Covered | 4 | `SkiaPageTests` |
| NavigationPage | Covered | 6 | `SkiaNavigationPageTests` |
| TabbedPage | Covered | 21 | `SkiaTabbedPageTests` |
| FlyoutPage | Covered | 22 | `SkiaFlyoutPageTests` |
| Shell | Covered | 22 | `ShellRoutingTests` |

### Layouts

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| StackLayout (vertical, horizontal) | Covered | 24 | `AlignmentTests`, `SkiaStackLayoutTests` |
| Grid | Covered | 4 | `SkiaGridTests` |
| FlexLayout | Covered | 15 | `SkiaFlexLayoutTests` |
| AbsoluteLayout | Covered | 8 | `SkiaAbsoluteLayoutTests` |
| ScrollView | Covered | 8 | `SkiaScrollViewTests` |
| ContentView | Covered | 3 | `ContentViewTests` |
| Border | Covered | 6 | `SkiaBorderTests` |
| Frame | Covered | 3 | `SkiaFrameTests` |

### Basic Controls

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| Label | Covered | 27 | `LabelPropertyMappingTests`, `SkiaLabelTests` |
| Button | Covered | 9 | `SkiaButtonTests` |
| Entry | Covered | 16 | `SkiaEntryTests` |
| Editor | Covered | 12 | `SkiaEditorTests` |
| CheckBox | Covered | 7 | `SkiaCheckBoxTests` |
| Switch | Covered | 8 | `SkiaSwitchTests` |
| Slider | Covered | 11 | `SkiaSliderTests` |
| Stepper | Covered | 11 | `SkiaStepperTests` |
| ProgressBar | Covered | 8 | `SkiaProgressBarTests` |
| ActivityIndicator | Covered | 6 | `SkiaActivityIndicatorTests` |
| Image | Covered | 7 | `SkiaImageTests` |
| ImageButton | Covered | 9 | `SkiaImageButtonTests` |
| BoxView | Covered | 3 | `SkiaBoxViewTests` |
| RadioButton | Covered | 9 | `SkiaRadioButtonTests` |

### Input Controls

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| Picker | Covered | 9 | `SkiaPickerTests` |
| DatePicker | Covered | 10 | `SkiaDatePickerTests` |
| TimePicker | Covered | 7 | `SkiaTimePickerTests` |
| SearchBar | Covered | 9 | `SkiaSearchBarTests` |

### Collection Controls

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| CollectionView | Covered | 11 | `SkiaCollectionViewTests` |
| ListView | Covered | 13 | `ListViewTests` |
| TableView | Covered | 21 | `SkiaTableViewTests` |
| CarouselView | Covered | 21 | `SkiaCarouselViewTests` |
| SwipeView | Covered | 24 | `SkiaSwipeViewTests` |
| RefreshView | Covered | 16 | `SkiaRefreshViewTests` |
| IndicatorView | Covered | 25 | `SkiaIndicatorViewTests` |

### Navigation & Routing

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| Push / pop | Covered | 6 | `SkiaNavigationPageTests` |
| Modal navigation | Covered | 15 | `ModalNavigationTests` |
| Shell routes | Covered | 5 | `ShellRoutingTests` |
| Query parameters | Covered | 4 | `ShellRoutingTests` |

### Alerts & Dialogs

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| DisplayAlert | Covered | 10 | `DialogBridgeTests` |
| DisplayActionSheet | Covered | 10 | `DialogBridgeTests` |
| DisplayPromptAsync | Covered | 5 | `DialogBridgeTests` |
| Modal pages | Covered | 15 | `ModalNavigationTests` |

### Gesture Recognizers

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| Tap | Covered | 16 | `GestureManagerPositionResolverTests`, `GestureRecognizerTests` |
| Pan | Covered | 4 | `GestureRecognizerTests` |
| Pinch | Covered | 4 | `GestureRecognizerTests` |
| Swipe | Covered | 10 | `GestureRecognizerTests` |
| Pointer | Covered | 3 | `GestureRecognizerTests` |
| Drag and drop | Covered | 48 | `DragPayloadTests`, `DropTargetTrackerTests`, `GestureRecognizerTests` |

### Graphics & Shapes

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| GraphicsView | Covered | 4 | `ShapeTests` |
| Rectangle | Covered | 6 | `ShapeTests` |
| Ellipse | Covered | 3 | `ShapeTests` |
| Line | Covered | 8 | `ShapeTests` |
| Path | Covered | 8 | `ShapeTests` |
| Polygon | Covered | 3 | `ShapeTests` |
| Polyline | Covered | 3 | `ShapeTests` |

### Font Management

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| Font registrar (AddFont) | Covered | 24 | `LinuxFontRegistrarTests` |
| Font manager / resolution | Covered | 2 | `FontFallbackManagerTests` |
| FontImageSource | Covered | 6 | `FontImageSourceTests` |
| Named sizes | Covered | 12 | `LinuxFontNamedSizeServiceTests` |

### WebView

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| URL and HTML sources | Covered | 65 | `WebViewHandlerTests`, `WpeWebViewSupportTests` |
| JavaScript evaluation | Covered | 24 | `WebViewHandlerTests`, `WpeWebViewSupportTests` |
| Navigation events | Covered | 2 | `WebViewHandlerTests` |
| Backend selection | Covered | 4 | `WpeWebViewSupportTests` |

### Animations

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| ViewExtensions (FadeTo, TranslateTo, ScaleTo, RotateTo) | Covered | 13 | `MauiViewAnimationTests`, `SkiaViewAnimationExtensionsTests` |
| Animation class and Easing | Covered | 26 | `EasingTests`, `LinuxAnimationManagerTests`, `MauiViewAnimationTests` |
| Ticker | Covered | 9 | `LinuxTickerTests` |

### VisualStateManager

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| Visual states (CommonStates) | Covered | 7 | `VisualStateBridgeTests` |
| Triggers | Covered | 6 | `TriggerPropagationTests` |
| Behaviors | Covered | 3 | `BehaviorAttachTests` |

### ControlTemplate

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| ControlTemplate on ContentView / ContentPage | Covered | 4 | `ControlTemplateHandlerTests` |
| ContentPresenter and TemplateBinding | Covered | 3 | `ControlTemplateHandlerTests` |

### Base View Properties

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| Opacity and IsVisible | Covered | 32 | `SkiaViewEdgeCaseTests`, `SkiaViewTests`, `ViewPropertyRenderingTests` |
| Transforms (rotation, scale, translation, anchor) | Covered | 10 | `ViewPropertyRenderingTests` |
| Shadow | Covered | 3 | `ViewPropertyRenderingTests` |
| Clip | Covered | 4 | `ViewPropertyRenderingTests` |
| AutomationId and semantics | Covered | 17 | `SemanticMapperTests`, `ViewPropertyRenderingTests` |

### FormattedText

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| Spans (colour, size, attributes, family) | Covered | 23 | `FormattedTextTests` |
| Span decorations | Covered | 2 | `FormattedTextTests` |
| Span gestures | Covered | 4 | `FormattedTextTests` |

### MenuBar

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| MenuBar and items | Covered | 35 | `MenuItemClickedEventArgsTests`, `SkiaMenuBarTests`, `SkiaMenuFlyoutTests` |
| Context menus (MenuFlyout) | Covered | 10 | `ContextFlyoutTests` |

### Essentials

| Item | Status | Tests | Backing tests |
|------|--------|-------|---------------|
| AppInfo | Covered | 6 | `EssentialsTests` |
| AppActions | Covered | 3 | `EssentialsTests` |
| Battery | Covered | 7 | `EssentialsTests` |
| Browser | Covered | 4 | `EssentialsTests` |
| Clipboard | Covered | 4 | `EssentialsTests`, `PrimarySelectionServiceTests` |
| Connectivity | Covered | 1 | `EssentialsTests` |
| DeviceDisplay | Covered | 18 | `EssentialsTests`, `HiDpiServiceTests` |
| DeviceInfo | Covered | 1 | `EssentialsTests` |
| Email | Covered | 4 | `EssentialsTests` |
| FilePicker | Covered | 6 | `EssentialsTests` |
| FileSystem | Covered | 8 | `EssentialsTests` |
| Launcher | Covered | 4 | `EssentialsTests` |
| Map | Covered | 13 | `EssentialsTests`, `MapTypeRoutingTests` |
| MediaPicker | Covered | 2 | `EssentialsTests` |
| Preferences | Covered | 4 | `EssentialsTests` |
| Screenshot | Covered | 3 | `EssentialsTests` |
| SecureStorage | Covered | 3 | `EssentialsTests` |
| SemanticScreenReader | Covered | 5 | `EssentialsTests` |
| Share | Covered | 5 | `EssentialsTests` |
| TextToSpeech | Covered | 3 | `EssentialsTests` |
| VersionTracking | Covered | 2 | `EssentialsTests` |
| Geolocation | Covered | 3 | `EssentialsTests` |
| WebAuthenticator | Covered | 8 | `EssentialsTests` |
| Accelerometer | Covered | 1 | `EssentialsTests` |
| Barometer | Covered | 1 | `EssentialsTests` |
| Compass | Covered | 2 | `EssentialsTests` |
| Contacts | Covered | 1 | `EssentialsTests` |
| Flashlight | Covered | 2 | `EssentialsTests` |
| Geocoding | Covered | 4 | `EssentialsParityTests` |
| Gyroscope | Covered | 1 | `EssentialsTests` |
| HapticFeedback | Covered | 3 | `EssentialsTests` |
| Magnetometer | Covered | 1 | `EssentialsTests` |
| OrientationSensor | Covered | 1 | `EssentialsTests` |
| PhoneDialer | Covered | 7 | `EssentialsTests` |
| SMS | Covered | 3 | `EssentialsTests` |
| Vibration | Covered | 2 | `EssentialsTests` |

## Tests not mapped to any category

1451 tests are not attributed to a category above (infrastructure, diagnostics, platform-only features such as tray, printing, IME, drag payloads). They still run in the suite.

`AbsoluteLayoutBoundsTests`, `AdaptiveStreamHeadersTests`, `AppIconCacheTests`, `AppImageDetectionTests`, `BackgroundColorWriteBackTests`, `BindableLayoutUpdateTests`, `BorderKeyboardActivationTests`, `ButtonLineBreakModeTests`, `ButtonPropertyMappingTests`, `ButtonTextMappingTests`, `CheckBoxColorTests`, `CheckBoxPropertyMappingTests`, `ClientDecorationsTests`, `ClientDecorationsWindowTests`, `ClipRepaintTests`, `ClipToBoundsTests`, `CollectionEmptyViewTests`, `CollectionHeaderFooterTests`, `CollectionRowInputTests`, `CollectionViewParityTests`, `ColumnWidthChangeTests`, `CommunityToolkitBridgeTests`, `ContentPlacementTests`, `CoreHandlerParityTests`, `CustomLayoutTests`, `DesiredSizeConstraintTests`, `DialogBridgeTests`, `DirtyRegionPerformanceTests`, `DmaBufTextureImporterTests`, `DragDataTests`, `DragDropServiceTests`, `DrawPerformanceTests`, `DropEventArgsCoordinateTests`, `EffectsPipelineTests`, `EnergySaverTests`, `EntryChromeTests`, `EntryPropertyMappingTests`, `EssentialsGapTests`, `EssentialsParityTests`, `EssentialsPatchesTests`, `EssentialsTests`, `FocusCommandTests`, `FormattedTextSelectionTests`, `GestureRecognizerTests`, `GlobalHotkeyServiceTests`, `GraphicsPathArcTests`, `GridAutoMarginTests`, `GridDefinitionsChangeTests`, `GridFixedRowsTests`, `GridIntegrationTests`, `GridStarMeasureTests`, `GtkModeSecondaryPumpTests`, `HandlerRegistrationTests`, `HiddenViewRepaintTests`, `HighContrastChangedEventArgsTests`, `HighContrastColorsTests`, `HighContrastServiceTests`, `HitTestPerformanceTests`, `HorizontalScrollWrapPanelTests`, `HotkeyEventArgsTests`, `HotkeyKeyTests`, `HotkeyModifiersTests`, `HybridWebViewBridgeTests`, `HybridWebViewHttpProxyTests`, `IconImageSourceServiceTests`, `ImageAspectFillClipTests`, `ImageButtonCornerTests`, `ImageCacheEvictionTests`, `ImageInStarRowTests`, `ImageSourceLoadingTests`, `ImageSourceServiceTests`, `IndicatorShapeTests`, `ItemsViewGestureParityTests`, `ItemsViewUpdateParityTests`, `ItemTemplateSelectorTests`, `ItemViewRecyclingTests`, `KdeContactsTests`, `LayoutSettleTests`, `LegacyStackLayoutTests`, `LibraryContentViewTests`, `LibraryHandlerSelectionTests`, `LinuxDragEventArgsTests`, `LinuxDropEventArgsTests`, `LinuxFontManagerCacheTests`, `ListViewRefreshTests`, `MapperParityTests`, `MauiCanvasCacheTests`, `MauiHandlerApiTests`, `MauiLayoutDiagnosticsTests`, `MauiLayoutManagerTests`, `MauiTemplateMainPageTests`, `MauiViewAnimationTests`, `MeasureArrangePerformanceTests`, `MeasureArrangePipelineTests`, `MediaElementParityTests`, `MediaTransportControlsTests`, `MercatorProjectionTests`, `MprisServiceTests`, `MultiWindowDragDropTests`, `MultiWindowTests`, `NavigationBarBackButtonAndBadgeTests`, `NavigationPageParityTests`, `NavigatorShapeLayoutTests`, `OpenMauiDoctorTests`, `PageContentAlignmentTests`, `PageInvariantsTests`, `PartialDamageTests`, `PasskeysServiceTests`, `PdfiumDocumentTests`, `PickerIsOpenTests`, `PickerTruncationTests`, `PlatformApplicationTests`, `PlatformTypeNameClashTests`, `PopupOverlayOriginTests`, `PortalFeatureTests`, `PortalOptionsTests`, `PortalRequestTests`, `PortalServiceIntegrationTests`, `PortalSettingsParsingTests`, `PositionChangedEventArgsTests`, `PrintServiceTests`, `RadioButtonTextStyleMappingTests`, `RemeasureAfterTextChangeTests`, `RemeasureAfterTextToggleTests`, `ResizeLogicalLayoutTests`, `ResourceCachePerformanceTests`, `RuntimeScaleTests`, `SamplePageSceneTests`, `ScaleChangedEventArgsTests`, `SchemeHandlerTests`, `ScrolledGesturePositionTests`, `ScrolledTileTapTests`, `ScrollViewContentHeightTests`, `ScrollViewOffsetTests`, `SecretServiceKeyringTests`, `ShapeTests`, `ShapeViewHandlerTests`, `ShellEffectiveFlyoutBehaviorTests`, `ShellFlyoutContentHeaderTests`, `ShellFlyoutHeaderBehaviorTests`, `ShellFlyoutHeaderScrollTests`, `ShellFlyoutHeaderTapTests`, `ShellFlyoutItemsTests`, `ShellFlyoutTemplateTests`, `ShellLazyPageTests`, `ShellNavBarTitleTests`, `ShellPageAlertTests`, `ShellPageFactoryTests`, `ShellPushedPageSizeTests`, `ShellSearchHandlerTests`, `ShellTabBarTests`, `ShellTitleViewTests`, `ShellToolbarItemTests`, `ShellTopTabsOverflowTests`, `ShellTopTabsTests`, `SkiaButtonTruncationTests`, `SkiaCarouselViewSnapTests`, `SkiaEntryEdgeCaseTests`, `SkiaEntryTextTheoryTests`, `SkiaLabelEdgeCaseTests`, `SkiaLabelTheoryTests`, `SkiaMapTests`, `SkiaNavigationPageTransitionTests`, `SkiaPdfViewTests`, `SkiaSliderEdgeCaseTests`, `SkiaSliderTheoryTests`, `SkiaStackLayoutEdgeCaseTests`, `SkiaViewVisibilityTheoryTests`, `SliderPropertyMappingTests`, `SliderThumbImageTests`, `SpanningAutoRowsTests`, `StackLayoutIntegrationTests`, `SwipeItemIconSceneTests`, `SwipeItemIconTests`, `SwipeViewParityTests`, `SystemAnimationsSettingTests`, `TabNavigationAndTextHookTests`, `TappableContainerHitTests`, `TextInputParityTests`, `ThirdPartyCompatFixTests`, `TileSourceTests`, `ToolbarShapeLayoutTests`, `ToolkitIconTintTests`, `ToolTipTests`, `TrayIconServiceTests`, `VideoFrameFormatsTests`, `VisualTreeElementLookupTests`, `VisualTreeInspectorTests`, `VulkanRenderTargetTests`, `WaylandDragDropServiceTests`, `WaylandTextInputV3ServiceTests`, `WebAuthenticatorSchemeTests`, `WindowActivationTests`, `WindowChromeTests`, `WindowFrameAndToolbarTests`, `WindowSyncTests`, `WpeKeycodeTests`, `WrappedCardLayoutTests`, `X11TouchTests`, `ZIndexTests`

