# ADRA Frontend - Visual Design Guide

## Color Palette

### Background Colors
```css
Primary Background: #0a0e1a ? #0f172a ? #0a0e1a (gradient)
Terminal Window: rgba(15, 23, 42, 0.9) ? rgba(15, 23, 42, 0.5)
Terminal Header: rgba(30, 41, 59, 0.5)
```

### Agent Colors
```css
DBA Agent:        #3b82f6 (Blue)
Safety Agent:     #a78bfa (Purple)  
Orchestrator:     #10b981 (Green)
```

### Thought Type Colors
```css
Observation:  #22d3ee (Cyan)
Thought:      #a78bfa (Purple)
Action:       #3b82f6 (Blue)
Validation:   #10b981 (Green)
Default:      #94a3b8 (Slate)
```

### Status Colors
```css
Connected:    #10b981 (Green)
Disconnected: #ef4444 (Red)
Online:       #10b981 (Green)
Offline:      #ef4444 (Red)
```

## Typography

### Font Families
- **UI/Body**: 'Inter', system-ui, sans-serif
- **Mono/Code**: 'JetBrains Mono', 'Fira Code', 'Consolas', monospace

### Font Sizes
- **Main Heading**: 1.875rem (30px)
- **Panel Headers**: 0.875rem (14px) - semibold
- **Body Text**: 0.875rem (14px)
- **Small Text**: 0.75rem (12px)
- **Labels**: 0.75rem (12px)

## Component Styles

### Terminal Window
```css
Border: 1px solid rgba(51, 65, 85, 0.5)
Border Radius: 0.75rem (12px)
Backdrop Blur: 16px
Shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.1)
Hover Transform: translateY(-2px)
```

### Terminal Dots
```css
Size: 0.75rem (12px) diameter
Spacing: 0.375rem (6px) margin-right
Effect: box-shadow: 0 0 8px currentColor
Colors: Red (#ef4444), Yellow (#facc15), Green (#10b981)
```

### Thought Items
```css
Border-Left: 4px solid (agent color)
Background: rgba(30, 41, 59, 0.5)
Padding: 0.75rem (12px)
Border Radius: 0.5rem (8px) on right side
Animation: slideIn 0.3s ease-out
Hover Transform: translateX(4px)
```

### Buttons

#### Primary Button
```css
Background: linear-gradient(to right, #2563eb, #3b82f6)
Color: white
Padding: 0.625rem 1rem
Border Radius: 0.5rem (8px)
Shadow: 0 10px 15px -3px rgba(29, 78, 216, 0.5)
Hover Transform: translateY(-2px)
```

#### Secondary Button
```css
Background: linear-gradient(to right, #334155, #475569)
Color: white
Padding: 0.625rem 1rem
Border Radius: 0.5rem (8px)
Hover Transform: translateY(-2px)
```

### Status Badge
```css
Display: inline-flex
Padding: 0.25rem 0.75rem
Border Radius: 9999px (fully rounded)
Font Size: 0.75rem (12px)
Font Weight: 600 (semibold)
Border: 1px solid (matching color with opacity)
```

### Stat Card
```css
Background: rgba(30, 41, 59, 0.3)
Border: 1px solid rgba(51, 65, 85, 0.3)
Padding: 0.75rem (12px)
Border Radius: 0.5rem (8px)
Transition: all 0.2s ease
```

## Animations

### Fade In
```css
@keyframes fadeIn {
  from { opacity: 0; }
  to { opacity: 1; }
}
Duration: 0.5s ease-out
```

### Slide In
```css
@keyframes slideIn {
  from { 
    opacity: 0; 
    transform: translateX(-20px); 
  }
  to { 
    opacity: 1; 
    transform: translateX(0); 
  }
}
Duration: 0.3s ease-out
```

### Pulse Glow
```css
@keyframes pulse-glow {
  0%, 100% { 
    opacity: 1; 
    box-shadow: 0 0 20px currentColor; 
  }
  50% { 
    opacity: 0.7; 
    box-shadow: 0 0 10px currentColor; 
  }
}
Duration: 2s ease-in-out infinite
```

## Spacing System

### Padding
- **Small**: 0.75rem (12px)
- **Medium**: 1rem (16px)
- **Large**: 1.5rem (24px)

### Gap
- **Tight**: 0.5rem (8px)
- **Normal**: 1rem (16px)
- **Relaxed**: 1.5rem (24px)

### Margin
- **Elements**: 0.5rem - 1.5rem
- **Sections**: 1.5rem (24px)

## Shadows

### Elevation Levels
```css
Level 1 (Cards): 0 10px 15px -3px rgba(0, 0, 0, 0.1)
Level 2 (Windows): 0 20px 25px -5px rgba(0, 0, 0, 0.1)
Level 3 (Hover): 0 20px 25px -5px rgba(0, 0, 0, 0.3)
Glow (Dots): 0 0 8px currentColor
```

## Layout

### Main Grid
```css
Desktop: 3 columns (thought stream: 2 cols, sidebar: 1 col)
Mobile: 1 column (stacked)
Gap: 1.5rem (24px)
Max Width: 80rem (1280px)
```

### Thought Stream
```css
Height: 700px
Overflow: auto
Spacing: 0.75rem (12px) between items
```

### Sidebar
```css
Spacing: 1.5rem (24px) between panels
Animation Delay: 0.1s (staggered appearance)
```

## Responsive Breakpoints

```css
Mobile: < 640px
Tablet: 640px - 1024px
Desktop: > 1024px
```

## Accessibility

### Contrast Ratios
- **White on Dark**: ? 7:1 (AAA)
- **Colored Text on Dark**: ? 4.5:1 (AA)
- **Badges**: ? 4.5:1 (AA)

### Focus States
- All interactive elements have visible focus states
- Keyboard navigation supported
- Screen reader friendly labels

## Best Practices

1. **Consistency**: Use defined color palette throughout
2. **Spacing**: Maintain 8px base grid system
3. **Animations**: Keep under 500ms for responsiveness
4. **Shadows**: Use sparingly for depth, not decoration
5. **Contrast**: Ensure text readability in all states
6. **Performance**: Prefer transform over position changes
7. **Accessibility**: Test with keyboard and screen readers
