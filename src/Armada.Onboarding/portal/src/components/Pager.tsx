interface PagerProps {
  pageNumber: number;
  totalPages: number;
  totalRecords: number;
  onPage: (page: number) => void;
}

export function Pager({ pageNumber, totalPages, totalRecords, onPage }: PagerProps) {
  const pages = Math.max(1, totalPages);
  return (
    <nav className="pager" aria-label="Pages">
      <button type="button" className="btn btn-sm" disabled={pageNumber <= 1} onClick={() => onPage(pageNumber - 1)}>Previous</button>
      <span>Page {pageNumber} of {pages}, {totalRecords} total</span>
      <button type="button" className="btn btn-sm" disabled={pageNumber >= pages} onClick={() => onPage(pageNumber + 1)}>Next</button>
    </nav>
  );
}
