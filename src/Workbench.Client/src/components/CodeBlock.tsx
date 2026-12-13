import { Highlight, themes } from 'prism-react-renderer';

interface CodeBlockProps {
  code: string;
  /** Prism language: 'markup' for XML, 'json' for JSON. */
  language: 'markup' | 'json';
}

/** Read-only code with VS Code Dark syntax colours (prism-react-renderer). */
const CodeBlock = ({ code, language }: CodeBlockProps) => (
  <Highlight theme={themes.vsDark} code={code.trim()} language={language}>
    {({ style, tokens, getLineProps, getTokenProps }) => (
      <pre
        className="border rounded p-3 mb-0 small"
        style={{ ...style, maxHeight: '42rem', overflow: 'auto' }}
      >
        <code>
          {tokens.map((line, i) => (
            <div key={i} {...getLineProps({ line })}>
              {line.map((token, key) => (
                <span key={key} {...getTokenProps({ token })} />
              ))}
            </div>
          ))}
        </code>
      </pre>
    )}
  </Highlight>
);

export default CodeBlock;
