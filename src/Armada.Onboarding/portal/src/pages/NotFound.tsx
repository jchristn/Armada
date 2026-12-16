import { Link } from 'react-router-dom';
import { PageHeader } from '../components/PageHeader';

export function NotFound() {
  return (
    <div className="narrow">
      <PageHeader title="Page not found" />
      <p><Link to="/">Go to the start page</Link></p>
    </div>
  );
}
