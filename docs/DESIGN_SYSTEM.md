# Design system  /  Renaissance

## Composition
The cover anchors Floating Album in both compact and wide layouts. The byline stays attached to the title. The deck occupies its own lower region. Album Cinema uses a central proportional crop and local top and bottom gradients. Show original brings the complete image over a diffused field. Lyric Theatre gives text the available width and optionally reserves artwork space on wide screens. Ambient Cinema places a light clock and date above metadata or lyrics.

## Tokens
| Role | Implementation |
| --- | --- |
| Base | #101113 player, #15161A preferences vicinity, #202126 popover, #25262A control surface |
| Type | #FAF8F3 main, #B7B6B7 secondary, #D7D6D8 time, album highlight mixed toward white |
| Typography | Segoe UI Variable Display and Text with Segoe UI fallback, light numerals, Georgia or Cambria for editorial contrast |
| Scale | 11 brand, 12 time and source, 13–16 controls, 26 compact title, up to 72 cinema title before user scaling |
| Space | 4, 8, 12, 16, 24, 32 DIP rhythm. Wide threshold 770 × 490. Thin deck below 410 DIP |
| Shapes | 12–14 DIP cover radius, 16 DIP popovers, half-height transport capsule, one-pixel hairlines |
| Depth | Diffuse sampled art, translucent deck, localized scrim, minimal text and cover shadows |
| Light | Default 1.6 DIP core, 10 bloom, 30 spread, 0.85 intensity. Monochrome strength reduced unless accent is requested |
| Motion | Cubic ease-out. Controls return in 150–160 ms and hide in 380 ms after 3.6 s idle. Cover 480–620 ms, palette 650 ms. Artwork zoom 1–1.03 |
| Input | Original vector playback paths. Visual hover, pressed, keyboard focus and disabled states. Accessible names, configurable motion and Tab reveal |

## Lyric choreography
| Style | Arrangement and motion |
| --- | --- |
| Classic | Left-aligned rolling column with vertical settling |
| Karaoke | Opposing line pair and rule, timed run highlight and lateral entrance |
| Kinetic | Two typographic scales on an opposing diagonal |
| Floating | Serif phrases at alternate anchors with phase-shifted drift |
| Focus and depth | Dominant center line, softer adjacent text and focus transition |
| Elastic | Editorial column, hairline and damped scale response |
| Orbit | Ellipse with held center and opposite-moving context |
| Constellation | Connected phrase positions with staggered emergence |
| Cascade | Stepped word groups with delayed vertical reveals |
| Minimal fade | Isolated serif line with a controlled opacity transition |

Reduced motion holds positions, bypasses cover motion and keeps lighting static. The rapid word treatment uses supplied timings only. Preview text is original. Inspect Player.xaml for templates, Deck.cs for glyphs and spacing, Scenes.cs for positioning, VerseView.cs for measurement and Perimeter.hlsl for light falloff.
