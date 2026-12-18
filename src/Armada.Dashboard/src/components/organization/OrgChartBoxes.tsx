import { useState, type DragEvent } from 'react';
import { Link } from 'react-router-dom';
import type { Employee, OrganizationAdvice, OrganizationTreeNode } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { employeeHref } from '../../lib/employees';
import { canDropOn, ORG_DRAG_TYPE } from '../../lib/organization';
import DutyBadges from '../employees/DutyBadges';
import NodeHealth from './NodeHealth';

interface OrgChartBoxesProps {
  trees: readonly OrganizationTreeNode[];
  employees: readonly Employee[];
  advice: Map<string, OrganizationAdvice[]>;
  provenance: (employee: Employee) => string;
  onPoint: (employee: Employee) => void;
  /** Move To, with a manager when the employee was dropped on one. */
  onMove: (employee: Employee, managerId?: string) => void;
}

/**
 * The chart drawn as boxes, managers above their teams. Dragging a box onto another is a shortcut for Move To, which
 * opens the same preview; every box also has the Move To button, and the outline view does the same by keyboard.
 */
export default function OrgChartBoxes({ trees, employees, advice, provenance, onPoint, onMove }: OrgChartBoxesProps) {
  const { t } = useLocale();
  const [dragged, setDragged] = useState<Employee | null>(null);
  const [over, setOver] = useState<string | null>(null);

  function box(node: OrganizationTreeNode) {
    const { employee } = node;
    const movable = employee.status !== 'Retired';
    const droppable = !!dragged && canDropOn(dragged, employee, employees);
    const describe = provenance(employee);
    const onDragOver = (event: DragEvent) => {
      if (!droppable) return;
      event.preventDefault();
      event.dataTransfer.dropEffect = 'move';
      setOver(employee.id);
    };
    const onDrop = (event: DragEvent) => {
      event.preventDefault();
      setOver(null);
      if (dragged && droppable) onMove(dragged, employee.id);
      setDragged(null);
    };
    return (
      <li key={employee.id} className="org-box-branch">
        <div className={`org-box${over === employee.id ? ' is-drop-target' : ''}${dragged?.id === employee.id ? ' is-dragged' : ''}`}
          draggable={movable} title={describe} data-employee-id={employee.id}
          onMouseEnter={() => onPoint(employee)} onFocus={() => onPoint(employee)}
          onDragStart={(event) => { event.dataTransfer.setData(ORG_DRAG_TYPE, employee.id); event.dataTransfer.effectAllowed = 'move'; setDragged(employee); }}
          onDragEnd={() => { setDragged(null); setOver(null); }}
          onDragOver={onDragOver} onDragLeave={() => setOver((current) => (current === employee.id ? null : current))} onDrop={onDrop}>
          <Link to={employeeHref(employee.id)} className="org-box-name">{employee.name}</Link>
          {employee.title && <span className="text-dim org-box-title">{employee.title}</span>}
          <DutyBadges duties={employee.duties} />
          <NodeHealth employee={employee} advice={advice.get(employee.id) ?? []} />
          <span className="org-box-provenance text-dim">{describe}</span>
          {movable && (
            <button type="button" className="btn btn-sm org-box-move" onClick={() => onMove(employee)} title={t('Choose a new manager. You see the authority it would lose before it moves.')}
              aria-label={t('Move {{name}} to...', { name: employee.name })}>{t('Move to...')}</button>
          )}
        </div>
        {node.reports.length > 0 && <ul className="org-box-reports">{node.reports.map(box)}</ul>}
      </li>
    );
  }

  return <ul className="org-boxes" aria-label={t('Org Chart')}>{trees.map(box)}</ul>;
}
