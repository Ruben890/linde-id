import compiledStyles from '../../generated/scanner.css';

// Only the build-generated, trusted stylesheet reaches the CSS parser. No consumer text is compiled.
export const scannerStyles = new CSSStyleSheet();
scannerStyles.replaceSync(compiledStyles);
