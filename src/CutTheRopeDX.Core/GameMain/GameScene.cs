using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;

using CutTheRopeDX.Framework;
using CutTheRopeDX.Framework.Core;
using CutTheRopeDX.Framework.Helpers;
using CutTheRopeDX.Framework.Media;
using CutTheRopeDX.Framework.Physics;
using CutTheRopeDX.Framework.Platform;
using CutTheRopeDX.Framework.Visual;
using CutTheRopeDX.GameMain.Tutorials;

namespace CutTheRopeDX.GameMain
{
    /// <summary>
    /// Core gameplay scene that owns the loaded level state, interactive objects, and HUD.
    /// </summary>
    internal sealed partial class GameScene : BaseElement, ITimelineDelegate, IButtonDelegation, IRocketDelegate, ITutorialWorld
    {
        /// <summary>
        /// Returns the largest value from four candidates.
        /// </summary>
        /// <param name="v1">The first candidate value.</param>
        /// <param name="v2">The second candidate value.</param>
        /// <param name="v3">The third candidate value.</param>
        /// <param name="v4">The fourth candidate value.</param>
        /// <returns>The maximum of the supplied values.</returns>
        private static float MaxOf4(float v1, float v2, float v3, float v4)
        {
            return v1 >= v2 && v1 >= v3 && v1 >= v4
                ? v1
                : v2 >= v1 && v2 >= v3 && v2 >= v4 ? v2 : v3 >= v2 && v3 >= v1 && v3 >= v4 ? v3 : v4 >= v2 && v4 >= v3 && v4 >= v1 ? v4 : -1f;
        }

        /// <summary>
        /// Returns the smallest value from four candidates.
        /// </summary>
        /// <param name="v1">The first candidate value.</param>
        /// <param name="v2">The second candidate value.</param>
        /// <param name="v3">The third candidate value.</param>
        /// <param name="v4">The fourth candidate value.</param>
        /// <returns>The minimum of the supplied values.</returns>
        private static float MinOf4(float v1, float v2, float v3, float v4)
        {
            return v1 <= v2 && v1 <= v3 && v1 <= v4
                ? v1
                : v2 <= v1 && v2 <= v3 && v2 <= v4 ? v2 : v3 <= v2 && v3 <= v1 && v3 <= v4 ? v3 : v4 <= v2 && v4 <= v3 && v4 <= v1 ? v4 : -1f;
        }

        /// <summary>
        /// Determines whether a constrained point has moved outside the playable screen bounds.
        /// </summary>
        /// <param name="p">The point to evaluate.</param>
        /// <returns><see langword="true"/> when the point is beyond the allowed bounds; otherwise, <see langword="false"/>.</returns>
        public bool PointOutOfScreen(ConstrainedPoint p)
        {
            // Mobile matches the WP7 kill bounds (+100/-50, scaled x3); the horizontal
            // margin stays as a safety net in both modes (the reference kills on Y only).
            float bottomMargin = ActivePhysicsConstants.UseMobilePhysicsModel ? 300f : 400f;
            float topMargin = ActivePhysicsConstants.UseMobilePhysicsModel ? 150f : 400f;
            return p.pos.Y > mapHeight + bottomMargin || p.pos.Y < -topMargin
                || p.pos.X < -SCREEN_WIDTH || p.pos.X > mapWidth + SCREEN_WIDTH;
        }

        /// <summary>
        /// Handles completion of XML loading for the current map and restarts the scene state.
        /// </summary>
        /// <param name="rootNode">The loaded XML root node.</param>
        /// <param name="_">The XML loader source identifier.</param>
        /// <param name="_1">The XML loader success flag.</param>
        public void XmlLoaderFinishedWithfromwithSuccess(XElement rootNode, string _, bool _1)
        {
            RootController rootController = Application.SharedRootController();
            string resolvedMapName = ResolveMapName(_);
            rootController.PrepareMapAndEnsureResources(rootNode, resolvedMapName);
            if (animateRestartDim)
            {
                AnimateLevelRestart();
                return;
            }
            Restart();
        }

        /// <summary>
        /// Resolves the persisted map name from an XML loader source string.
        /// </summary>
        /// <param name="source">The XML loader source path or virtual identifier.</param>
        /// <returns>The filename for disk-backed maps, or the current root-controller map name for virtual reload sources.</returns>
        private static string ResolveMapName(string source)
        {
            return string.IsNullOrWhiteSpace(source) || source.Contains("://", StringComparison.Ordinal)
                ? Application.SharedRootController().MapName
                : Path.GetFileName(source);
        }

        /// <summary>
        /// Plays the active Om Nom greeting animation and matching sounds.
        /// </summary>
        public void ShowGreeting()
        {
            // A scripted greeting - Om Nom tipping the Paddington hat - plays alone: the chat
            // greeting would leave the classic skin with no animation at all, since it has no
            // directional turns, and the hat tip would never run to hand the hat over.
            bool scriptedGreeting = TargetAnimation?.HasScriptedGreeting == true;

            // On a two-Om-Nom level, randomly greet with the mutual chat instead of the wave.
            // TryShowChatGreeting returns false for diagonal/coincident pairs, falling back here.
            if (!scriptedGreeting && targets.Count == 2 && RND_RANGE(0, 1) == 0 && TryShowChatGreeting())
            {
                return;
            }

            // General greeting: the primary Om Nom waves.
            TargetAnimation?.Play(TargetAnimationState.Greeting);
            // A scripted greeting is unvoiced: the hat tip carries neither the wave sound nor the
            // Christmas bell that otherwise rings over the seasonal greeting.
            if (!scriptedGreeting)
            {
                SoundMgr.PlayOmNomSound(Resources.Snd.MonsterGreeting, TargetAnimation?.SkinDefinition);
                if (SpecialEvents.IsXmas && Preferences.GetIntForKey("PREFS_SELECTED_OMNOM") == 0)
                {
                    SoundMgr.PlaySound(Resources.Snd.XmasBell);
                }
            }
        }

        /// <summary>
        /// Rolls for the two-Om-Nom chat greeting as a random idle reaction. Called when an
        /// Om Nom's idle timer fires on an eligible level. When it starts a chat, both Om Noms'
        /// idle timers are reset so the reaction is not re-triggered mid-hand-off.
        /// </summary>
        /// <returns><see langword="true"/> when a chat greeting was started; otherwise, <see langword="false"/>.</returns>
        private bool TryStartChatReaction()
        {
            if (targets.Count != 2
                || targets[0].Idle.HasPendingChat
                || targets[1].Idle.HasPendingChat
                || targets[0].Feeding.IsFed
                || targets[1].Feeding.IsFed
                || RND_RANGE(0, ChatReactionOdds - 1) != 0)
            {
                return false;
            }

            if (!TryShowChatGreeting())
            {
                return false;
            }

            targets[0].Idle.ScheduleIdle(RND_RANGE(5, 20));
            targets[1].Idle.ScheduleIdle(RND_RANGE(5, 20));
            return true;
        }

        /// <summary>
        /// Makes the two Om Noms turn their heads toward each other. A randomly chosen Om Nom
        /// turns first; the other follows a fixed 1.0s later, matching Time Travel's chat
        /// hand-off. Each Om Nom's direction is auto-detected from position; diagonal or
        /// coincident pairs are skipped.
        /// </summary>
        /// <returns><see langword="true"/> when a chat greeting was started; otherwise, <see langword="false"/>.</returns>
        private bool TryShowChatGreeting()
        {
            if (targets.Count != 2 || targets[0].targetObject == null || targets[1].targetObject == null)
            {
                return false;
            }

            (TargetAnimationState first, TargetAnimationState second)? states = ChatGreeting.ResolveStates(
                targets[0].targetObject.x, targets[0].targetObject.y,
                targets[1].targetObject.x, targets[1].targetObject.y);
            if (!states.HasValue)
            {
                return false;
            }

            // Each Om Nom's direction is fixed by position; only the order is randomized.
            int firstIndex = RND_RANGE(0, 1);
            int secondIndex = 1 - firstIndex;
            TargetAnimationState firstState = firstIndex == 0 ? states.Value.first : states.Value.second;
            TargetContext secondTarget = targets[secondIndex];
            TargetAnimationState secondState = secondIndex == 0 ? states.Value.first : states.Value.second;
            if (!secondTarget.Idle.TryScheduleChat(secondState))
            {
                return false;
            }

            // Initiator turns now; the other follows a fixed beat later.
            targets[firstIndex].animation?.Play(firstState);
            SoundMgr.PlayOmNomSound(Resources.Snd.MonsterGreeting, targets[firstIndex].animation?.SkinDefinition);

            dd.CallObjectSelectorParamafterDelay(
                new DelayedDispatcher.DispatchFunc(Selector_showSecondChatGreeting), null, ChatGreetingGapSeconds);
            return true;
        }

        /// <summary>
        /// Timeline selector callback that plays the second Om Nom's chat greeting one
        /// fixed beat after the first.
        /// </summary>
        /// <param name="param">Unused timeline payload.</param>
        private void Selector_showSecondChatGreeting(FrameworkTypes param)
        {
            if (targets.Count != 2)
            {
                return;
            }

            TargetContext second = null;
            TargetAnimationState state = default;
            for (int ti = 0; ti < targets.Count; ti++)
            {
                if (targets[ti].Idle.TryConsumeChat(out state))
                {
                    second = targets[ti];
                    break;
                }
            }

            if (second?.targetObject == null)
            {
                return;
            }

            second.animation?.Play(state);
            SoundMgr.PlayOmNomSound(Resources.Snd.MonsterGreeting, second.animation?.SkinDefinition);
        }

        /// <inheritdoc />
        public override void Hide()
        {
            gravityState.RemoveButtonsFrom(this);
            if (waterLayer != null)
            {
                waterLayer.PrepareToRelease();
                waterLayer.Dispose();
                waterLayer = null;
            }
            // The half bodies belong to the primary candy's lifecycle, which goes away with the scene;
            // only a half-finished load can still be holding one here.
            pendingLeftHalf = null;
            pendingRightHalf = null;
            Lantern.RemoveAllLanterns();
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                dd?.Dispose();
                dd = null;
                camera?.Dispose();
                camera = null;
                back?.Dispose();
                back = null;
                tutorialSignTints?.Dispose();
                tutorialSignTints = null;
            }
            base.Dispose(disposing);
        }

        /// <summary>
        /// Updates scene layout when fullscreen mode changes.
        /// </summary>
        /// <param name="isFullscreen">Whether fullscreen mode is enabled.</param>
        public void FullscreenToggled(bool isFullscreen)
        {
            _ = isFullscreen;
            RelayoutHud();
        }

        /// <summary>
        /// Places the in-game chrome for the current viewport.
        /// </summary>
        /// <remarks>
        /// The collected-stars row is scaled by <see cref="FrameworkTypes.ContentScale"/>, the
        /// same boost menu content gets on a narrow viewport, read here rather than passed in: a
        /// parameter meant one caller could hand the HUD a scale that disagreed with the rest of
        /// the frame, and the one that took the default handed it 1 on every fullscreen toggle.
        /// The row is grown from the screen's top-left corner rather than about each icon's own
        /// center, so it stays flush against the corner instead of bleeding past it: each icon is
        /// center-anchored, which already keeps it centered on its own position as it scales, so
        /// multiplying that position by the scale is enough to grow the whole row from the corner
        /// with no extra correction term. Slots are sized by the empty star frame rather than each
        /// icon's current one: a resize landing while a pickup's fill animation was on a narrow
        /// frame otherwise left that icon parked on top of its neighbour.
        /// </remarks>
        public void RelayoutHud()
        {
            float hudScale = ContentScale;
            PlaceLevelLabel();

            for (int i = 0; i < 3; i++)
            {
                hudStar[i].x = ((hudStarSlotWidth * i) + (hudStarSlotWidth / 2)) * hudScale;
                hudStar[i].y = hudStarSlotHeight / 2f * hudScale;
                hudStar[i].scaleX = hudStar[i].scaleY = hudScale;
            }
            LayOutTimeTravelHudStars();
            UpdateBackgroundScale();
        }

        /// <summary>
        /// Projects the camera onto the viewport again, without a frame of gameplay having run.
        /// </summary>
        /// <remarks>
        /// The fit is otherwise applied by <see cref="Update"/>, which a paused scene never gets:
        /// a window resized while the pause menu was up left the world drawn for the shape it had
        /// when it was paused, and the background - whose cover scale is measured through the
        /// camera's - short of the edges it no longer reached. Safe to call outside the update
        /// loop, because the fit reads the tracked position and writes only what gets drawn.
        /// </remarks>
        public void RelayoutCamera()
        {
            ApplyCameraFit(ScreenPresentation.Instance.Snapshot);
        }

        /// <summary>
        /// Sizes and positions the level-name label for the current viewport.
        /// </summary>
        /// <remarks>
        /// Both insets are margins from their own edge of the viewport, so both grow with the HUD
        /// the label belongs to: a label drawn half again as large against a margin that stayed
        /// where it was would sit proportionally tighter into the corner the larger it got. The
        /// Y offset was once a negative fine-tune of the font's metrics and was deliberately held
        /// unscaled for that reason; it is a real margin now, and is treated like the X one.
        /// </remarks>
        private void PlaceLevelLabel()
        {
            BaseElement levelLabel = staticAniPool?.GetChildWithName("levelLabel");
            if (levelLabel == null)
            {
                return;
            }

            float hudScale = ContentScale;
            levelLabel.scaleX = levelLabel.scaleY = hudScale;
            levelLabel.x = LayoutMath.CornerAnchoredOffset(LevelLabelInsetX, levelLabel.width, hudScale, farEdge: false);

            bool isChinese = LanguageHelper.IsCurrentAny(Language.LANGZH, Language.LANGZHTW);
            float bottomInset = isChinese ? LevelLabelInsetYCJK : LevelLabelInsetY;
            levelLabel.y = VisibleBounds.h
                + LayoutMath.CornerAnchoredOffset(-bottomInset, levelLabel.height, hudScale, farEdge: true);
        }

        /// <summary>
        /// Computes the scale that makes a background texture cover the region of world the
        /// screen exposes, letting the axis with room to spare crop.
        /// </summary>
        /// <remarks>
        /// The art is one screen of the shape the game was drawn for, and the camera decides how
        /// much world a screen of the current shape sees. Covering that region is a cover fit
        /// against it: on a window taller in proportion, the height drives the scale and the
        /// width crops; on a wider one, the width drives it. A fit by width alone leaves the art
        /// short of the top and bottom edges of a tall window, and grows so much on a level whose
        /// map is narrower than the screen that the repeat's seam is dragged into view. At the
        /// shape the art was drawn for the two axes agree, so this is the authored scale exactly.
        /// </remarks>
        /// <param name="texture">Background texture to measure.</param>
        /// <returns>A safe cover scale for the background texture.</returns>
        private float GetBackgroundCoverScale(Texture2D texture)
        {
            if (texture == null || texture._realWidth <= 0 || texture._realHeight <= 0)
            {
                return 1f;
            }

            float cameraScale = camera?.Scale ?? 1f;
            if (cameraScale <= 0f || float.IsNaN(cameraScale) || float.IsInfinity(cameraScale))
            {
                return 1f;
            }

            // The region of world a screen of this shape exposes, which is the viewport taken back
            // through the camera's own scale. Covering that is an ordinary cover fit against it.
            Rectangle visible = ScreenPresentation.Instance.Snapshot.VisibleBounds;
            Rectangle worldWindow = new(0f, 0f, visible.w / cameraScale, visible.h / cameraScale);
            float scale = LayoutMath.Cover(texture._realWidth, texture._realHeight, worldWindow).Scale;
            return scale <= 0f || float.IsNaN(scale) || float.IsInfinity(scale) ? 1f : scale;
        }

        /// <summary>
        /// Sizes and places the background for the region of world the screen currently exposes.
        /// </summary>
        private void UpdateBackgroundScale()
        {
            backgroundScale = GetBackgroundCoverScale(backTexture);
            if (back == null || backTexture == null)
            {
                return;
            }

            back.scaleX = backgroundScale;
            back.scaleY = backgroundScale;

            // Centered on the design screen: the frame the art and every level's placement inside
            // it were drawn against. Growing about that center carries the art out past whichever
            // edges the window reveals, where growing about its top-left corner would only push it
            // down and to the right and leave the far edges to the repeat. It stays put in the
            // world as the camera moves, so a level taller than the screen still scrolls past it.
            back.x = (SCREEN_WIDTH / 2f / backgroundScale) - (backTexture._realWidth / 2f);
            back.y = (SCREEN_HEIGHT / 2f / backgroundScale) - (backTexture._realHeight / 2f);
            gravityState.RelayoutEarthAnimations(back.x, back.y);
        }

        /// <summary>
        /// Width of the world the camera shows at once, in world units: the 320-unit screen every
        /// level was composed against, at the map scale of three. Locking the width rather than
        /// fitting the level to the window keeps the picture the size it was drawn at on every
        /// window shape, and is what gives a level wider than one screen somewhere to scroll.
        /// </summary>
        private const float LockedViewWidth = 960f;

        /// <summary>
        /// Height of the screen levels were composed against, in world units: 480 authored units
        /// at the map scale of three. Only the opening pan reads it, because whether a level pans
        /// is a property of the level rather than of the window it happens to be played in.
        /// </summary>
        private const float AuthoredScreenHeight = 1440f;

        /// <summary>
        /// The region of world the camera shows at once, in world units.
        /// </summary>
        /// <remarks>
        /// Only the width is fixed, so the height is whatever the window's shape makes of it.
        /// Nothing here is scaled to contain the level: the window is the whole of what the camera
        /// shows, which is what leaves a level larger than one screen somewhere to scroll.
        /// </remarks>
        /// <param name="snapshot">The viewport to measure against.</param>
        /// <returns>The window's extent, horizontally and vertically.</returns>
        private static Vector CameraWindowExtent(ViewportLayoutSnapshot snapshot)
        {
            Rectangle viewport = snapshot.VisibleBounds;

            // Before the first real viewport arrives there is no shape to read, so stand in the
            // screen the levels were composed against rather than divide by nothing.
            return viewport.w > 0f
                ? Vect(LockedViewWidth, viewport.h * LockedViewWidth / viewport.w)
                : Vect(LockedViewWidth, AuthoredScreenHeight);
        }

        /// <summary>
        /// How far the camera window may travel across the level on each axis.
        /// </summary>
        /// <remarks>
        /// Measured against the window rather than the design box. The window is everything the
        /// camera shows, so the level's reach past it is exactly the travel available, and the
        /// viewport's shape - already spent on the window's height - is not counted twice.
        /// </remarks>
        /// <param name="snapshot">The viewport to measure against.</param>
        /// <returns>Travel available horizontally and vertically.</returns>
        private Vector CameraScrollable(ViewportLayoutSnapshot snapshot)
        {
            Vector window = CameraWindowExtent(snapshot);
            return Vect(
                MathF.Max(0f, cameraBounds.w - window.X),
                MathF.Max(0f, cameraBounds.h - window.Y));
        }

        /// <summary>
        /// The range the tracking may drive the camera through: the positions of the window's
        /// top-left corner that keep the window inside the level.
        /// </summary>
        /// <remarks>
        /// Measured from <see cref="cameraBounds"/>'s own origin rather than from world zero. A
        /// level wider than the design box is laid out centered on it, so its left edge sits at a
        /// negative world X; a range starting at zero would strand that half outside what the
        /// camera can reach and pin it against the right edge for everything past the level's
        /// midpoint. An axis the level does not exceed contributes no extent, leaving the one
        /// position that shows the whole level on that axis.
        /// </remarks>
        /// <param name="snapshot">The viewport to measure against.</param>
        /// <returns>The origin of the range and its extent on each axis.</returns>
        private Rectangle CameraTrackingRange(ViewportLayoutSnapshot snapshot)
        {
            Vector scrollable = CameraScrollable(snapshot);
            return new Rectangle(cameraBounds.x, cameraBounds.y, scrollable.X, scrollable.Y);
        }

        /// <summary>
        /// Where the tracking should drive the camera to center the window on a focus point, kept
        /// inside <see cref="CameraTrackingRange"/>.
        /// </summary>
        /// <remarks>
        /// The half-window the focus is centered on is the window's own, not the design box's.
        /// Centering a locked window on half of a box it no longer matches would offset the camera
        /// by the difference and track the focus point off to one side of the picture.
        /// </remarks>
        /// <param name="focus">World point the camera is following.</param>
        /// <param name="snapshot">The viewport to measure against.</param>
        /// <returns>The clamped camera position.</returns>
        private Vector BoundedCameraPosition(Vector focus, ViewportLayoutSnapshot snapshot)
        {
            Vector window = CameraWindowExtent(snapshot);
            Rectangle range = CameraTrackingRange(snapshot);
            return Vect(
                Math.Clamp(focus.X - (window.X / 2f), range.x, range.x + range.w),
                Math.Clamp(focus.Y - (window.Y / 2f), range.y, range.y + range.h));
        }

        /// <summary>
        /// Whether the level is drawn larger than the screen it was composed against, and so opens
        /// with a pan across itself.
        /// </summary>
        /// <remarks>
        /// The opening pan belongs to levels drawn larger than that screen, not to every level a
        /// wide monitor happens to crop, so the height is read against the authored screen rather
        /// than against the window. Gating it on the window instead made an ordinary level open
        /// with a fly-in that swallowed the first touches.
        /// </remarks>
        /// <returns><see langword="true"/> when the level exceeds the authored screen.</returns>
        private bool LevelExceedsAuthoredScreen()
        {
            return cameraBounds.w > 0f
                && cameraBounds.h > 0f
                && (cameraBounds.w > LockedViewWidth || cameraBounds.h > AuthoredScreenHeight);
        }

        /// <summary>
        /// Places the region of the level the camera shows for the current viewport.
        /// </summary>
        /// <remarks>
        /// The width of that region is fixed at <see cref="LockedViewWidth"/>, so the picture is
        /// the size it was composed at whatever shape the window is, and a level wider than one
        /// screen scrolls instead of shrinking. Fitting the level to the viewport instead is why a
        /// level authored twice the usual width had no horizontal scroll range on any window.
        /// </remarks>
        /// <param name="snapshot">The viewport to place against.</param>
        private void ApplyCameraFit(ViewportLayoutSnapshot snapshot)
        {
            Rectangle viewport = snapshot.VisibleBounds;
            if (cameraBounds.w <= 0f || cameraBounds.h <= 0f || viewport.w <= 0f)
            {
                return;
            }

            Vector window = CameraWindowExtent(snapshot);
            Vector scrollable = CameraScrollable(snapshot);

            // The anchor is read from where the tracking has driven the camera, which nothing here
            // writes back to. A placement that took its anchor from its own previous result would
            // re-apply the centering offset afresh on every pass and walk the camera off the level.
            float anchorX = GameplayCamera.Anchor(camera.pos.X, cameraBounds.x, scrollable.X);
            float anchorY = GameplayCamera.Anchor(camera.pos.Y, cameraBounds.y, scrollable.Y);

            camera.ApplyFit(new CameraFit(
                viewport.w / LockedViewWidth,
                new Rectangle(
                    ScrollOrigin(cameraBounds.x, cameraBounds.w, window.X, scrollable.X, anchorX),
                    ScrollOrigin(cameraBounds.y, cameraBounds.h, window.Y, scrollable.Y, anchorY),
                    window.X,
                    window.Y)));
            RelayoutWaterCoverage(snapshot);
        }

        /// <summary>
        /// Places the visible region's origin on one axis: at the anchor within the level's scroll
        /// range where the level exceeds the window, and centered on the level where it does not.
        /// </summary>
        /// <param name="boundsOrigin">The level's origin on this axis.</param>
        /// <param name="boundsExtent">The level's extent on this axis.</param>
        /// <param name="windowExtent">The window's extent on this axis, in world units.</param>
        /// <param name="scrollable">How far the level reaches past the window on this axis.</param>
        /// <param name="anchor">Position within the scroll range, 0 to 1.</param>
        /// <returns>World coordinate of the visible region's near edge on this axis.</returns>
        private static float ScrollOrigin(
            float boundsOrigin,
            float boundsExtent,
            float windowExtent,
            float scrollable,
            float anchor)
        {
            return scrollable > 0f
                ? boundsOrigin + (scrollable * anchor)
                : boundsOrigin - ((windowExtent - boundsExtent) / 2f);
        }

        /// <summary>Extends water through any world exposed beyond the authored level frame.</summary>
        private void RelayoutWaterCoverage(ViewportLayoutSnapshot snapshot)
        {
            if (camera.Scale <= 0f)
            {
                return;
            }

            Rectangle viewport = snapshot.VisibleBounds;
            easterEggScreen = viewport;
            if (pauseSwitcherWaves != null)
            {
                pauseSwitcherWaves.x = viewport.x;
                pauseSwitcherWaves.y = viewport.y;
                pauseSwitcherWaves.Resize(viewport.w, viewport.h);
            }
            if (waterLayer == null)
            {
                return;
            }

            float visibleLeft = camera.RenderPos.X;
            float visibleRight = visibleLeft + (viewport.w / camera.Scale);
            float visibleBottom = camera.RenderPos.Y + (viewport.h / camera.Scale);

            float authoredLeft = mapWidth < SCREEN_WIDTH ? 0f : mapOriginX;
            float authoredRight = mapWidth < SCREEN_WIDTH ? SCREEN_WIDTH : mapOriginX + mapWidth;
            waterLayer.RelayoutCoverage(
                MathF.Min(authoredLeft, visibleLeft),
                MathF.Max(authoredRight, visibleRight),
                MathF.Max(mapOriginY + mapHeight, visibleBottom));
            waterLayer.RelayoutViewportClip(camera.RenderPos, camera.Scale);
        }

        /// <summary>
        /// Timeline selector callback that transitions the scene to the lost state.
        /// </summary>
        /// <param name="param">Unused timeline payload.</param>
        private void Selector_gameLost(FrameworkTypes param)
        {
            GameLost();
        }

        /// <summary>
        /// Timeline selector callback that transitions the scene to the won state.
        /// </summary>
        /// <param name="param">Unused timeline payload.</param>
        private void Selector_gameWon(FrameworkTypes param)
        {
            SoundMgr.EnableLoopedSounds(false);
            if (!gameplayFlow.CompleteWinTransition())
            {
                // A restart claimed the level while the win was still presenting. Leave the result
                // pending: Show clears it, so the abandoned win never reaches the results box.
                return;
            }

            if (pendingLevelResult is LevelResult result)
            {
                pendingLevelResult = null;
                gameSceneDelegate?.GameWon(result);
            }
        }

        /// <summary>
        /// Timeline selector callback that begins the level restart animation.
        /// </summary>
        /// <param name="param">Unused timeline payload.</param>
        private void Selector_animateLevelRestart(FrameworkTypes param)
        {
            AnimateLevelRestart();
        }

        /// <summary>
        /// Timeline selector callback that triggers the greeting animation and sound.
        /// </summary>
        /// <param name="param">Unused timeline payload.</param>
        private void Selector_showGreeting(FrameworkTypes param)
        {
            ShowGreeting();
        }

        /// <summary>
        /// Timeline selector callback that starts the candy blink animation.
        /// </summary>
        /// <param name="param">Unused timeline payload.</param>
        private void Selector_doCandyBlink(FrameworkTypes param)
        {
            DoCandyBlink();
        }

        /// <summary>
        /// Delayed-dispatch callback that completes one candy transport.
        /// </summary>
        /// <param name="param">
        /// The <see cref="CandyTransportSession"/> enqueued when the candy entered the transporter.
        /// Anything else is ignored, as is a session the candy has since replaced.
        /// </param>
        private void Selector_teleport(FrameworkTypes param)
        {
            Teleport(param as CandyTransportSession);
        }

        /// <summary>
        /// Restores the candy transform and color after temporary visual effects (singleton = candies[0]).
        /// </summary>
        private void RestoreCandyProperties()
        {
            RestoreCandyProperties(candies[0]);
        }

        /// <summary>
        /// Restores a specific candy's transform and color after temporary visual effects.
        /// </summary>
        private static void RestoreCandyProperties(CandyContext ctx)
        {
            ctx.WholeBody.Visual.passTransformationsToChilds = false;
            foreach (BaseElement visual in ctx.HandCatchVisuals())
            {
                visual.scaleX = visual.scaleY = ctx.HandCatchScale;
            }
            ctx.WholeBody.Visual.color = RGBAColor.solidOpaqueRGBA;
        }

        /// <summary>
        /// Resolves the logical candy that owns <paramref name="point"/> - either its whole body's
        /// point or, for a split candy, one of its halves' points.
        /// </summary>
        /// <param name="point">The physics point to resolve.</param>
        /// <returns>
        /// The owning candy, or <see langword="null"/> when no candy owns the point. It used to fall
        /// back to <c>candies[0]</c>, which silently handed an unrelated point to the primary candy;
        /// a split half only resolved that way by accident, because the primary happens to own the
        /// halves. Callers decide what an unowned point means.
        /// </returns>
        private CandyContext CandyForPointOrNull(ConstrainedPoint point)
        {
            if (point == null)
            {
                return null;
            }

            for (int i = 0; i < candies.Count; i++)
            {
                CandyContext ctx = candies[i];
                if (ctx.WholeBody.Point == point)
                {
                    return ctx;
                }

                SplitCandyState split = ctx.Lifecycle.Split;
                if (split != null
                    && (split.Left.Body.Point == point || split.Right.Body.Point == point))
                {
                    return ctx;
                }
            }

            return null;
        }

        /// <summary>
        /// Timeline selector callback that restores the candy after it leaves a lantern.
        /// </summary>
        /// <param name="param">Released candy physics point.</param>
        private void Selector_revealCandyFromLantern(FrameworkTypes param)
        {
            ConstrainedPoint releasedPoint = param as ConstrainedPoint;
            _ = LanternRelease.RestoreReleasedCandy(candies, releasedPoint);
        }

        /// <summary>
        /// Normalizes an angle into the range of negative PI to positive PI.
        /// </summary>
        /// <param name="a">The angle to normalize.</param>
        /// <returns>The normalized angle.</returns>
        public static float FBOUND_PI(float a)
        {
            return a > MathF.PI ? a - MathF.Tau : a < -MathF.PI ? a + MathF.Tau : a;
        }

        /// <summary>
        /// Handles exhaustion of a rocket currently carrying the candy.
        /// </summary>
        /// <param name="r">The rocket that has exhausted its fuel.</param>
        public void Exhausted(Rocket r)
        {
            CandyContext ctx = RocketBoundCandy(r);
            if (ctx != null)
            {
                _ = ctx.Lifecycle.Attachments.TryReleaseRocket(r);
                ctx.WholeBody.Point.disableGravity = IsCandyGravitySuppressed(ctx);
            }
        }

        /// <summary>
        /// Chooses the equivalent source angle nearest to a target angle.
        /// </summary>
        /// <param name="ta">The target angle to compare against.</param>
        /// <param name="fa">The source angle to normalize near the target.</param>
        /// <returns>The source angle adjusted by full rotations to be closest to the target angle.</returns>
        private static float NearestAngleTofrom(float ta, float fa)
        {
            float minus360 = fa - DEG_360;
            float plus360 = fa + DEG_360;
            return MathF.Abs(fa - ta) < MathF.Abs(minus360 - ta) && MathF.Abs(fa - ta) < MathF.Abs(plus360 - ta)
                ? fa
                : MathF.Abs(minus360 - ta) < MathF.Abs(plus360 - ta) ? minus360 : NearestAngleTofrom(ta, plus360);
        }

        /// <summary>
        /// Calculates the smallest angular difference between two angles.
        /// </summary>
        /// <param name="a">The first angle.</param>
        /// <param name="b">The second angle.</param>
        /// <returns>The absolute minimum angle between the two inputs.</returns>
        private static float MinAngleBetweenAandB(float a, float b)
        {
            float normalizedDelta;
            for (normalizedDelta = MathF.Abs(a - b); normalizedDelta > DEG_360; normalizedDelta -= DEG_360)
            {
            }
            normalizedDelta = MathF.Abs(normalizedDelta);
            if (normalizedDelta > DEG_180)
            {
                normalizedDelta -= DEG_360;
            }
            return MathF.Abs(normalizedDelta);
        }

        /// <summary>
        /// The maximum number of concurrent touches tracked by the scene.
        /// </summary>
        public const int MAX_TOUCHES = 5;

        /// <summary>
        /// The delay before the restart dim animation advances.
        /// </summary>
        public const float DIM_TIMEOUT = 0.15f;

        /// <summary>
        /// Restart state value for fading the dim overlay in.
        /// </summary>
        public const int RESTART_STATE_FADE_IN = 0;

        /// <summary>
        /// Restart state value for fading the dim overlay out.
        /// </summary>
        public const int RESTART_STATE_FADE_OUT = 1;

        /// <summary>
        /// Selector state for moving an element downward.
        /// </summary>
        public const int S_MOVE_DOWN = 0;

        /// <summary>
        /// Selector state for waiting between movements.
        /// </summary>
        public const int S_WAIT = 1;

        /// <summary>
        /// Selector state for moving an element upward.
        /// </summary>
        public const int S_MOVE_UP = 2;

        /// <summary>
        /// Camera mode that tracks a split candy half.
        /// </summary>
        public const int CAMERA_MOVE_TO_CANDY_PART = 0;

        /// <summary>
        /// Camera mode that tracks the full candy body.
        /// </summary>
        public const int CAMERA_MOVE_TO_CANDY = 1;

        /// <summary>
        /// Button identifier for the gravity toggle.
        /// </summary>
        public const int BUTTON_GRAVITY = 0;

        /// <summary>
        /// The timeout window for combo rope cuts.
        /// </summary>
        public const float SCOMBO_TIMEOUT = 0.2f;

        /// <summary>
        /// The score awarded for a rope cut.
        /// </summary>
        public const int SCUT_SCORE = 10;

        /// <summary>
        /// The maximum number of candy losses allowed before game over handling changes.
        /// </summary>
        public const int MAX_LOST_CANDIES = 3;

        /// <summary>
        /// The time window for counting multiple ropes cut at once.
        /// </summary>
        public const float ROPE_CUT_AT_ONCE_TIMEOUT = 0.1f;

        /// <summary>
        /// The pickup radius used for stars.
        /// </summary>
        public const int STAR_RADIUS = 42;

        /// <summary>
        /// The radius around Om Nom that triggers mouth-open behavior.
        /// </summary>
        public const float MOUTH_OPEN_RADIUS = 200f;

        /// <summary>
        /// The frame skip interval applied to blink timing.
        /// </summary>
        public const int BLINK_SKIP = 3;

        /// <summary>
        /// The duration to keep the mouth-open state active.
        /// </summary>
        public const float MOUTH_OPEN_TIME = 1f;

        /// <summary>
        /// The minimum delay between pump activations.
        /// </summary>
        public const float PUMP_TIMEOUT = 0.05f;

        /// <summary>
        /// The default camera follow speed.
        /// </summary>
        public const int CAMERA_SPEED = 14;

        /// <summary>
        /// The speed multiplier applied to moving socks.
        /// </summary>
        public const float SOCK_SPEED_K = 0.9f;

        /// <summary>
        /// The vertical offset used when testing sock collisions.
        /// </summary>
        public const int SOCK_COLLISION_Y_OFFSET = 85;

        /// <summary>
        /// The interaction radius used for bubbles.
        /// </summary>
        public const int BUBBLE_RADIUS = 60;

        /// <summary>
        /// The interaction radius used for wheel objects.
        /// </summary>
        public const int WHEEL_RADIUS = 110;

        /// <summary>
        /// The movement radius used for grab interactions.
        /// </summary>
        public const int GRAB_MOVE_RADIUS = 65;

        /// <summary>
        /// The target-relative Y pivot ratio used by the night sleep pulse overlay.
        /// </summary>
        private const float SleepPulsePivotYRatio = 433f / 480f;

        /// <summary>
        /// The interval between looping night sleep sounds.
        /// </summary>
        private const float NightSleepSoundInterval = 4f;

        /// <summary>
        /// The interaction radius for remote-control objects.
        /// </summary>
        public const int RC_CONTROLLER_RADIUS = 90;

        /// <summary>
        /// Initial state for the candy blink sequence.
        /// </summary>
        public const int CANDY_BLINK_INITIAL = 0;

        /// <summary>
        /// State for blinking the candy star highlight.
        /// </summary>
        public const int CANDY_BLINK_STAR = 1;

        /// <summary>
        /// Tutorial animation state for showing the prompt.
        /// </summary>
        public const int TUTORIAL_SHOW_ANIM = 0;

        /// <summary>
        /// Tutorial animation state for hiding the prompt.
        /// </summary>
        public const int TUTORIAL_HIDE_ANIM = 1;

        /// <summary>
        /// Animation index for the normal earth state.
        /// </summary>
        public const int EARTH_NORMAL_ANIM = 0;

        /// <summary>
        /// Animation index for the inverted earth state.
        /// </summary>
        public const int EARTH_UPSIDEDOWN_ANIM = 1;

        /// <summary>
        /// Dispatcher used for delayed selector callbacks.
        /// </summary>
        private DelayedDispatcher dd;

        /// <summary>
        /// Delegate notified when the scene reaches win or loss conditions.
        /// </summary>
        public IGameSceneDelegate gameSceneDelegate;

        /// <summary>
        /// Animation pool for gameplay objects.
        /// </summary>
        private readonly AnimationsPool aniPool;

        /// <summary>
        /// Animation pool for particle effects.
        /// </summary>
        private readonly AnimationsPool particlesAniPool;

        /// <summary>
        /// Layer containing decals and other overlay visuals.
        /// </summary>
        private readonly BaseElement decalsLayer;

        /// <summary>
        /// Animation pool for static HUD and decoration objects.
        /// </summary>
        private readonly AnimationsPool staticAniPool;

        /// <summary>
        /// Pollen particle renderer used by applicable levels.
        /// </summary>
        private PollenDrawer pollenDrawer;

        /// <summary>
        /// Primary background tile map.
        /// </summary>
        private TileMap back;

        /// <summary>
        /// Primary background texture used for computing scale.
        /// </summary>
        private readonly Texture2D backTexture;

        /// <summary>
        /// Cached background scale derived from internal screen width.
        /// </summary>
        private float backgroundScale = 1f;

        /// <summary>
        /// The active Om Nom gameplay object.
        /// </summary>
        private GameObject TargetObject => targets.Count > 0 ? targets[0].targetObject : null;

        /// <summary>
        /// Controller for Om Nom animation state transitions.
        /// </summary>
        private ITargetAnimationBackend TargetAnimation => targets.Count > 0 ? targets[0].animation : null;

        /// <summary>
        /// Support visual attached to certain level setups.
        /// </summary>
        private Image support;

        /// <summary>
        /// The main candy gameplay object.
        /// </summary>
        private GameObject Candy => candies[0].WholeBody.Visual;

        /// <summary>
        /// The base candy sprite for split or layered visuals.
        /// </summary>
        private GameObject CandyMain => candies[0].WholeBody.Main;

        /// <summary>
        /// The top candy sprite for split or layered visuals.
        /// </summary>
        private GameObject CandyTop => candies[0].WholeBody.Top;

        /// <summary>
        /// The constrained point currently representing the candy anchor.
        /// </summary>
        private ConstrainedPoint CandyPoint => candies[0].WholeBody.Point;

        /// <summary>All independent candies in the level. Single-candy packs hold one element.</summary>
        private readonly List<CandyContext> candies = [];

        /// <summary>All Om Noms in the level. Single-target packs hold one element.</summary>
        private readonly List<TargetContext> targets = [];

        /// <summary>The vector Om Nom a tap on the target plays over the frozen level.</summary>
        private readonly EasterEggOmNom easterEgg = new();

        /// <summary>The visible screen region the easter egg's dim covers.</summary>
        private Rectangle easterEggScreen = new(0f, 0f, SCREEN_WIDTH, SCREEN_HEIGHT);

        /// <summary>True while a press that began on Om Nom is waiting for its release.</summary>
        private bool overOmNom;

        /// <summary>
        /// Gets a value indicating whether the primary Om Nom wears the classic skin, the only one
        /// the vector artwork depicts, so the only one whose tap plays the easter egg.
        /// </summary>
        private bool EasterEggMatchesTarget =>
            TargetObject != null && TargetAnimation?.SkinDefinition == null;

        /// <summary>Gets a value indicating whether the easter egg is holding the level.</summary>
        internal bool EasterEggHoldsLevel => easterEgg.FreezesGameplay;

        /// <summary>
        /// Spends a press on the easter egg while it holds the level: it dismisses the egg once Om
        /// Nom is showing, and is swallowed while only the dim is fading up.
        /// </summary>
        /// <returns><see langword="true"/> when the egg took the press.</returns>
        internal bool DismissEasterEgg()
        {
            if (!easterEgg.FreezesGameplay)
            {
                return false;
            }
            _ = easterEgg.Cancel();
            return true;
        }

        /// <summary>
        /// Gets or sets the chance that a tap on Om Nom plays the Experiments tap idle. The
        /// Experiments menus answer the tap this way in place of the vector easter egg.
        /// </summary>
        internal float ExperimentsTapChance { get; set; } = 0.5f;

        /// <summary>
        /// Answers a tap on Om Nom under the Experiments menus: rolls <see cref="ExperimentsTapChance"/>
        /// and, when it comes up, plays the tap idle. Only an idling Om Nom answers, so a tap never
        /// cuts into feeding, a reaction or another idle.
        /// </summary>
        /// <returns><see langword="true"/> when the tap idle started.</returns>
        private bool TryPlayExperimentsTapIdle()
        {
            if (TargetAnimation is not OriginalTargetAnimationBackend { HasExperimentsIdles: true } original
                || !original.IsPlaying(TargetAnimationState.IdleLoop)
                || Random.Shared.NextSingle() >= ExperimentsTapChance)
            {
                return false;
            }
            original.PlayExperimentsTapIdle();
            return true;
        }

        /// <summary>Removes the easter egg at once, with no closing fade.</summary>
        internal void ClearEasterEgg()
        {
            easterEgg.Clear();
            overOmNom = false;
        }

        /// <summary>Draws the easter egg in screen space, over everything drawn before it.</summary>
        internal void DrawEasterEgg()
        {
            easterEgg.Draw(easterEggScreen);
        }

        /// <summary>True once the first &lt;candy&gt; element has claimed the pre-built primary candy (candies[0]).</summary>
        private bool primaryCandyClaimed;

        /// <summary>
        /// All active grab/bungee objects in the loaded level.
        /// </summary>
        private List<Grab> bungees;

        /// <summary>Index over every rope in the level, hook ropes and the candy connector alike.</summary>
        private RopeRegistry ropes;

        /// <summary>The elastic rope joining the two candies in a candiesConnected level, or null.</summary>
        private Bungee candyConnector;

        /// <summary>Whether the level joins its two candies with the connecting elastic.</summary>
        private bool candiesConnected;

        /// <summary>
        /// Whether the connecting elastic is finger-cuttable. Defaults to <see langword="true"/>
        /// (a normal rope); only an explicit <c>candiesConnectedBreakable="false"</c> makes it a
        /// chain, mirroring grab <c>breakable</c>. (The original defaulted the connector to a chain;
        /// this default is chosen for consistency with <c>breakable</c>.)
        /// </summary>
        private bool candiesConnectedBreakable;

        /// <summary>Rest/limit length of the connecting elastic, already scaled.</summary>
        private float candiesConnectedLength;

        /// <summary>Fixed delay between the first and second Om Nom in a two-Om-Nom chat greeting (Time Travel hand-off).</summary>
        private const float ChatGreetingGapSeconds = 1.0f;

        /// <summary>
        /// One-in-N odds that an idle reaction on a two-Om-Nom level becomes a chat greeting.
        /// </summary>
        private const int ChatReactionOdds = 3;

        /// <summary>
        /// All active razor objects in the loaded level.
        /// </summary>
        private List<Razor> razors;

        /// <summary>
        /// All active spike objects in the loaded level.
        /// </summary>
        private List<Spikes> spikes;

        /// <summary>
        /// All collectible stars in the loaded level.
        /// </summary>
        private List<Star> stars;

        /// <summary>
        /// All active bubble objects in the loaded level.
        /// </summary>
        private List<Bubble> bubbles;

        /// <summary>
        /// All active pump objects in the loaded level.
        /// </summary>
        private List<Pump> pumps;

        /// <summary>
        /// All active steam tube objects in the loaded level.
        /// </summary>
        private List<SteamTube> tubes;

        /// <summary>
        /// All active bamboo tube objects in the loaded level.
        /// </summary>
        private List<BambooTube> bambooTubes;

        /// <summary>
        /// All active sock objects in the loaded level.
        /// </summary>
        private List<Sock> socks;

        /// <summary>
        /// All active bouncer objects in the loaded level.
        /// </summary>
        private List<Bouncer> bouncers;

        /// <summary>
        /// All active rotated circle objects in the loaded level.
        /// </summary>
        private List<RotatedCircle> rotatedCircles;

        /// <summary>
        /// All active rocket objects in the loaded level.
        /// </summary>
        private List<Rocket> rockets;

        /// <summary>Buttons that stop and restart time.</summary>
        private List<PauseSwitcher> pauseSwitchers;

        /// <summary>Screen-covering effect shown while time is stopped.</summary>
        private PauseSwitcherWaves pauseSwitcherWaves;

        /// <summary>
        /// Whether time is currently stopped. Objects that stop with it are told at their update
        /// call instead of keeping their own copy. The iOS mover gate also checks for clock
        /// elements, which this port does not have.
        /// </summary>
        private bool timeFrozen;

        /// <summary>The time-freeze button a pointer is holding, or <see langword="null"/>.</summary>
        private PauseSwitcherTouch? pauseSwitcherTouch;

        /// <summary>
        /// All active mechanical hand objects in the loaded level.
        /// </summary>
        private List<MechanicalHand> hands;

        /// <summary>
        /// All active snail objects in the loaded level.
        /// </summary>
        private List<Snail> snailobjects;

        /// <summary>Owns all tutorial prompt state for the loaded scene.</summary>
        private TutorialDirector tutorialDirector;

        /// <summary>Owns the recolored sign frames the loaded level's tutorials draw from.</summary>
        private TutorialSignTints tutorialSignTints;

        /// <summary>
        /// All active ghost objects in the loaded level.
        /// </summary>
        private List<Ghost> ghosts;

        /// <summary>
        /// All active mouse objects in the loaded level.
        /// </summary>
        private List<Mouse> mice;

        /// <summary>
        /// Manager for composite mouse interactions.
        /// </summary>
        private MiceObject miceManager;

        /// <summary>
        /// Manager for conveyor belt interactions.
        /// </summary>
        private ConveyorBeltObject conveyors;

        /// <summary>
        /// All ant path segments in the current level.
        /// </summary>
        private List<AntsPathSegment> antsPathsSegments;

        /// <summary>
        /// All ant paths in the current level.
        /// </summary>
        private List<AntsPath> antsPaths;

        /// <summary>Atlas quad holding the left split-candy sprite.</summary>
        private const int SplitCandyLeftQuad = 8;

        /// <summary>Atlas quad holding the right split-candy sprite.</summary>
        private const int SplitCandyRightQuad = 9;

        /// <summary>
        /// The left half body built while <c>&lt;candyL&gt;</c> parses, held until the halves are
        /// handed to the primary candy's lifecycle. Null outside loading.
        /// </summary>
        private CandyBody pendingLeftHalf;

        /// <summary>
        /// The right half body built while <c>&lt;candyR&gt;</c> parses, held until the halves are
        /// handed to the primary candy's lifecycle. Null outside loading.
        /// </summary>
        private CandyBody pendingRightHalf;

        /// <summary>
        /// The default horizontal scale applied to the Om Nom target.
        /// </summary>
        private float targetBaseScaleX = 1f;

        /// <summary>
        /// The default vertical scale applied to the Om Nom target.
        /// </summary>
        private float targetBaseScaleY = 1f;

        /// <summary>Number of simultaneous pointer gestures supported by gameplay.</summary>
        private const int PointerGestureCount = 5;

        /// <summary>Authoritative per-pointer rope-cut gesture state.</summary>
        private readonly PointerGestureState[] pointerGestures = new PointerGestureState[PointerGestureCount];

        /// <summary>Whether an outcome allows visual-only pointer trails while gameplay input is blocked.</summary>
        internal bool AcceptsVisualOnlyPointerInput => gameplayFlow.HasOutcome;

        /// <summary>
        /// Current rope physics time scale.
        /// </summary>
        private float ropePhysicsSpeed;

        /// <summary>
        /// Current water surface height.
        /// </summary>
        private float waterLevel;

        /// <summary>
        /// Current water movement speed.
        /// </summary>
        private float waterSpeed;

        /// <summary>
        /// Water simulation layer for underwater levels.
        /// </summary>
        private WaterElement waterLayer;

        /// <summary>
        /// The HUD star animations that show collected stars.
        /// </summary>
        private readonly Animation[] hudStar = new Animation[3];

        /// <summary>
        /// Width of one slot in the HUD star row, taken from the empty star frame.
        /// </summary>
        /// <remarks>
        /// An icon's own width follows whichever frame it is drawing, and the fill animation's
        /// frames are trimmed narrower than the empty one, so the row cannot be spaced by it.
        /// </remarks>
        private readonly int hudStarSlotWidth;

        /// <summary>
        /// Height of one slot in the HUD star row, taken from the empty star frame.
        /// </summary>
        private readonly int hudStarSlotHeight;

        /// <summary>
        /// The gameplay camera.
        /// </summary>
        private Camera2D camera;

        /// <summary>
        /// The width of the loaded map in world units.
        /// </summary>
        private float mapWidth;

        /// <summary>
        /// The height of the loaded map in world units.
        /// </summary>
        private float mapHeight;

        /// <summary>
        /// The X origin of the loaded map.
        /// </summary>
        private float mapOriginX;

        /// <summary>
        /// The Y origin of the loaded map.
        /// </summary>
        private float mapOriginY;

        /// <summary>
        /// The level's extent in world units. The camera shows a viewport-sized region of this
        /// and scrolls along whichever axis the level reaches past it.
        /// </summary>
        private Rectangle cameraBounds;

        // private bool spiderTookCandy;

        /// <summary>
        /// Whether the camera should remain locked to its current target.
        /// </summary>
        private bool fastenCamera;

        /// <summary>
        /// Atomic ownership ticket for the ghost bubble parked behind a merged candy's own bubble.
        /// It is released when that bubble pops or the ticket is replaced, and is
        /// <see langword="null"/> whenever no second ghost is waiting.
        /// </summary>
        private ParkedGhostBubble parkedGhostBubble;

        /// <summary>Atomic ticket waiting for the lantern's delayed capture callback.</summary>
        private PendingLanternCapture pendingLanternCapture;

        /// <summary>
        /// The number of ropes cut within the active combo window.
        /// </summary>
        private int ropesCutAtOnce;

        /// <summary>
        /// Remaining time in the active rope-cut combo window.
        /// </summary>
        private float ropeAtOnceTimer;

        /// <summary>
        /// Whether click-to-cut input mode is enabled.
        /// </summary>
        private readonly bool clickToCut;

        /// <summary>
        /// The number of stars collected in the level.
        /// </summary>
        public int starsCollected;

        /// <summary>
        /// The elapsed level time.
        /// </summary>
        public float time;

        /// <summary>The completed result awaiting the delayed win callback.</summary>
        private LevelResult? pendingLevelResult;

        /// <summary>
        /// The initial camera distance to the candy anchor.
        /// </summary>
        public float initialCameraToCandyDistance;

        /// <summary>Single owner of the restart-dim machine and the win/lose flags.</summary>
        public readonly LevelFlowState gameplayFlow = new();

        /// <summary>
        /// Whether restart should animate through the dim overlay.
        /// </summary>
        public bool animateRestartDim;

        /// <summary>
        /// Whether camera motion is temporarily frozen.
        /// </summary>
        public bool freezeCamera;

        /// <summary>
        /// The current camera follow mode.
        /// </summary>
        public int cameraMoveMode;

        /// <summary>
        /// Whether touch input is temporarily ignored.
        /// </summary>
        public bool ignoreTouches;

        /// <summary>
        /// Whether the opening camera pan is still travelling toward the level.
        /// </summary>
        /// <remarks>
        /// The pan mode is entered once, by <see cref="StartCamera"/>, and left once, when the
        /// camera lands within a pixel of the point it is chasing - so the mode alone is the whole
        /// flight, and gameplay resumes only after the picture has actually come to rest. Reading
        /// <c>ignoreTouches</c> here instead would end the hold a hundred pixels early, while the
        /// camera is still visibly moving. The pan always terminates: the point it chases cannot
        /// move while gameplay is held.
        /// </remarks>
        private bool IntroPanIsRunning => camera.type == CAMERATYPE.CAMERASPEEDPIXELS;

        /// <summary>
        /// Whether the loaded level uses night-specific behavior.
        /// </summary>
        public bool nightLevel;

        /// <summary>Single owner of authored gravity, orientation, input, physics, and presentation.</summary>
        public readonly GravityState gravityState = new();

        /// <summary>
        /// Whether the loaded map declares a split candy. Level metadata, parsed before the split
        /// lifecycle exists, so the loader cannot ask the primary candy's lifecycle instead.
        /// </summary>
        private bool levelAuthorsSplitCandy;

        /// <summary>
        /// Optional string to load as a name for the level.
        /// </summary>
        public string levelName;

        /// <summary>
        /// Count of tummy teaser interactions completed in the scene.
        /// </summary>
        public int tummyTeasers;

        /// <summary>
        /// The last recorded touch position for scene-level gestures.
        /// </summary>
        public Vector slastTouch;

        /// <summary>
        /// Represents one rendered cut segment between two touch positions.
        /// </summary>
        public sealed class FingerCut : FrameworkTypes
        {
            /// <summary>
            /// The world-space start position of the cut segment.
            /// </summary>
            public Vector start;

            /// <summary>
            /// The world-space end position of the cut segment.
            /// </summary>
            public Vector end;

            /// <summary>
            /// The rendered width at the start of the cut segment.
            /// </summary>
            public float startSize;

            /// <summary>
            /// The rendered width at the end of the cut segment.
            /// </summary>
            public float endSize;

            /// <summary>
            /// The color used to render the cut segment.
            /// </summary>
            public RGBAColor c;
        }

        // private sealed class SCandy : ConstrainedPoint
        // {
        // public bool good;

        // public float speed;

        // public float angle;

        // public float lastAngleChange;
        // }

    }
}
