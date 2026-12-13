import { Highlight, themes } from 'prism-react-renderer';

interface XmlCodeBlockProps {
  code: string;
}

/** Read-only XML with VS Code Dark syntax colours (prism-react-renderer). */
const XmlCodeBlock = ({ code }: XmlCodeBlockProps) => (
  <Highlight theme={themes.vsDark} code={code.trim()} language="markup">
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

export default XmlCodeBlock;
