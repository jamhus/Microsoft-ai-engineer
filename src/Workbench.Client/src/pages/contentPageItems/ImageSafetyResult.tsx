import type { ImageSafetyResult as Result } from '../../models/imageSafetyTypes';

/** The possible hazards first, as a warning, then what is visible in the image. */
const ImageSafetyResult = ({ result }: { result: Result }) => (
  <div className="d-flex flex-column gap-3">
    {result.potentialHazards.length > 0 && (
      <div className="alert alert-danger mb-0" role="alert">
        <h2 className="h5">
          <i className="bi bi-exclamation-triangle-fill me-2" aria-hidden="true" />
          Möjliga risker
        </h2>
        <Items items={result.potentialHazards} />
      </div>
    )}

    <div className="card">
      <div className="card-body">
        <h2 className="h5">
          <i className="bi bi-eye me-2" aria-hidden="true" />
          Det här syns
        </h2>
        <p>{result.sceneDescription}</p>
        <div className="d-flex flex-wrap gap-1 mb-3">
          {result.equipment.map((item) => (
            <span key={item} className="badge text-bg-secondary">
              {item}
            </span>
          ))}
        </div>
        <Items items={result.observedFacts} />
      </div>
    </div>
  </div>
);

export default ImageSafetyResult;

const Items = ({ items }: { items: string[] }) => (
  <ul className="mb-0 ps-3">
    {items.map((item) => (
      <li key={item}>{item}</li>
    ))}
  </ul>
);
