---
name: MadarApp
description: Plain, mobile-first interface for an internal app.
colors:
  primary: "#0f5c4d"
  primary-strong: "#0a4439"
  on-primary: "#ffffff"
  background: "#ffffff"
  surface: "#f3f6f5"
  text: "#16201d"
  text-muted: "#4d5b56"
  border: "#7a8984"
  danger: "#b3261e"
typography:
  headline:
    fontFamily: "system-ui, -apple-system, Segoe UI, Roboto, sans-serif"
    fontSize: "1.5rem"
    lineHeight: 1.25
  body:
    fontFamily: "system-ui, -apple-system, Segoe UI, Roboto, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.5
rounded:
  md: "8px"
spacing:
  sm: "8px"
  md: "16px"
  lg: "24px"
components:
  button:
    backgroundColor: "{colors.primary}"
    textColor: "{colors.on-primary}"
    rounded: "{rounded.md}"
    padding: "0 24px"
    height: "44px"
  button-hover:
    backgroundColor: "{colors.primary-strong}"
  button-quiet:
    textColor: "{colors.primary}"
    height: "44px"
---

# Design System: MadarApp

## Overview

The starting system every Madar app shares: quiet, legible, and quick to load. These tokens match `src/web/src/styles/tokens.css`; change both together.

## Colors

One green for actions on white and pale neutral surfaces. Primary marks actions and focus. Danger marks errors only, always with text.

## Typography

The device's system font, so nothing is downloaded. Body text is at least 1rem.

## Layout

Mobile first: one column up to 40rem, wider only through `min-width` queries. Content is at most 40rem wide. Touch targets are at least 44px high.

## Shapes

Controls use an 8px radius.

## Components

- **Button**: solid primary, one per form.
- **Quiet button**: text only, for secondary actions.
- **Input**: always has a visible label.
- **Lists**: handle loading, error and empty states.

## Do's and Don'ts

- Do keep a visible focus outline.
- Do give text at least 4.5:1 contrast.
- Don't use color alone to carry meaning.
- Don't load fonts, scripts or images from other origins; the content security policy blocks them.
