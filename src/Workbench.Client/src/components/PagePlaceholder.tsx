interface PagePlaceholderProps {
  title: string;
  description: string;
  /** Optional Bootstrap Icons class, e.g. "bi-chat-dots". */
  icon?: string;
}

const PagePlaceholder = ({ title, description, icon }: PagePlaceholderProps) => {
  return (
    <div className="px-0" style={{ maxWidth: 820 }}>
      <div className="d-flex align-items-center gap-2 mb-2">
        {icon && <i className={`bi ${icon} fs-3`} aria-hidden="true" />}
        <h1 className="h3 mb-0">{title}</h1>
        <span className="badge text-bg-secondary ms-1">Placeholder</span>
      </div>
      <p className="text-secondary">{description}</p>
      <div
        className="border border-2 rounded p-4 text-secondary mt-3"
        style={{ borderStyle: 'dashed' }}
      >
        Implementation arrives in its dedicated slice.
      </div>
    </div>
  );
};

export default PagePlaceholder;
