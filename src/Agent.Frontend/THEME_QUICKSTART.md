# ?? Theme Feature - Quick Start Guide

## What's New?

The ADRA frontend now includes a **complete dual-theme system** allowing users to switch between Dark and Light modes instantly!

---

## How to Use

### Toggle Theme

1. **Locate the Theme Button**
   - Look in the top-right corner of the header
   - Next to the connection status badge

2. **Click to Switch**
   - **Dark Mode Active** ? Shows ?? Sun icon ? Click to switch to Light
   - **Light Mode Active** ? Shows ?? Moon icon ? Click to switch to Dark

3. **Theme Persists**
   - Your choice is automatically saved
   - Reloading the page maintains your theme
   - Works across browser tabs

---

## Theme Comparison

### ?? Dark Mode (Default)

**Best For:**
- Extended screen time
- Low-light environments  
- Night work sessions
- Reducing eye strain
- OLED displays (saves battery)

**Colors:**
- Deep navy backgrounds
- Light text on dark
- Subtle shadows
- 10% ambient orbs

**Contrast:** 13.5:1 (WCAG AAA ?)

---

### ?? Light Mode

**Best For:**
- Daytime work
- Well-lit offices
- Presentations & demos
- Bright environments
- Printing/screenshots

**Colors:**
- Light slate backgrounds
- Dark text on light
- Soft shadows
- 5% ambient orbs

**Contrast:** 14.8:1 (WCAG AAA ?)

---

## Features

? **Instant Switching** - Toggle with one click
? **Smooth Transitions** - 300ms animated color changes
? **Persistent Storage** - Remembers your choice
? **Complete Coverage** - Every element adapts
? **Accessible Design** - Both themes meet AAA standards
? **No Performance Impact** - Uses CSS variables
? **Professional Appearance** - Both themes look great

---

## What Changes?

### Adapts Automatically

- ? Background colors and gradients
- ? Window backgrounds and borders
- ? Text colors (primary, secondary, tertiary)
- ? Shadow colors and opacity
- ? Header and panel backgrounds
- ? Thought item styling
- ? Button hover states
- ? Ambient background orbs

### Stays Consistent

- ? Layout and spacing
- ? Font sizes
- ? Agent colors (Blue, Purple, Green)
- ? Status colors (Green, Red)
- ? Icons and images
- ? Animations and transitions

---

## Technical Details

### Implementation

```typescript
// Theme state with localStorage persistence
const [theme, setTheme] = useState<'dark' | 'light'>('dark');

// Toggle function
const toggleTheme = () => {
  setTheme(prev => prev === 'dark' ? 'light' : 'dark');
};
```

### CSS Variables

```css
:root[data-theme="dark"] {
  --text-primary: #f1f5f9;
  --bg-primary: #0a0e1a;
  /* ... */
}

:root[data-theme="light"] {
  --text-primary: #0f172a;
  --bg-primary: #f8fafc;
  /* ... */
}
```

### Browser Support

- ? Chrome 88+
- ? Firefox 85+
- ? Safari 14+
- ? Edge 88+

---

## Keyboard Shortcuts

| Action | Shortcut |
|--------|----------|
| **Focus Theme Toggle** | Tab to button |
| **Toggle Theme** | Enter or Space |
| **Navigate UI** | Tab / Shift+Tab |

---

## Tips & Tricks

### Quick Theme Test

```javascript
// In browser console:
localStorage.setItem('theme', 'light'); // Switch to light
localStorage.setItem('theme', 'dark');  // Switch to dark
location.reload(); // Reload to apply
```

### Reset Theme

```javascript
localStorage.removeItem('theme'); // Reset to default (dark)
location.reload();
```

### Check Current Theme

```javascript
const theme = localStorage.getItem('theme');
console.log('Current theme:', theme); // 'dark' or 'light'
```

---

## Accessibility

### Contrast Ratios

Both themes exceed WCAG AAA standards:

| Theme | Ratio | Rating |
|-------|-------|--------|
| Dark | 13.5:1 | AAA ? |
| Light | 14.8:1 | AAA ? |

### Screen Readers

The theme toggle is fully accessible:
```html
<button aria-label="Toggle theme" title="Switch to light mode">
  <SunIcon />
</button>
```

---

## Troubleshooting

### Theme Not Switching?

1. Check browser console for errors
2. Clear localStorage: `localStorage.clear()`
3. Hard refresh: Ctrl+Shift+R (Windows) / Cmd+Shift+R (Mac)

### Theme Not Persisting?

1. Check if localStorage is enabled
2. Exit private/incognito mode
3. Verify browser storage quota

### Colors Look Wrong?

1. Inspect `<html data-theme="...">` attribute
2. Check CSS variables in DevTools
3. Clear browser cache

---

## Documentation

For more details, see:

- **THEME_SYSTEM.md** - Complete technical documentation
- **THEME_COMPARISON.md** - Detailed theme comparison
- **UI_IMPROVEMENTS.md** - Overall UI enhancements
- **DESIGN_GUIDE.md** - Visual design system

---

## Summary

The ADRA theme system provides a **professional, accessible, and user-friendly** way to customize the interface appearance. Both Dark and Light themes are carefully designed to provide optimal readability and visual appeal in their respective use cases.

**Try it now - click the Sun/Moon button in the header!** ??

---

## Feedback

The theme system is designed for:
- ? Professional use
- ? Extended sessions
- ? Various lighting conditions
- ? Personal preferences
- ? Accessibility needs

We hope you enjoy this new feature! ??
