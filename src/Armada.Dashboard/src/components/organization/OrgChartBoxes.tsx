import { useState, type DragEvent } from 'react';
import { Link } from 'react-router-dom';
import type { Employee, Freeze, OrganizationAdvice, OrganizationTreeNode } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { employeeHref, jobTitle } from '../../lib/employees';
import { canDropOn, ORG_DRAG_TYPE } from '../../lib/organization';
import DutyBadges from '../employees/DutyBadges';
import NextWakeLine from '../orders/NextWakeLine';
import ActionMenu from '../shared/ActionMenu';
import NodeHealth, { HealthDot } from './NodeHealth';

interface OrgChartBoxesProps {
  trees: readonly OrganizationTreeNode[];
  employees: readonly Employee[];
  advice: Map<string, OrganizationAdvice[]>;
  freezes: Map<string, Freeze>;
  provenance: (employee: Employee) => string;
  onPoint: (employee: Employee) => void;
  /** Move To, with a manager when the employee was dropped on one. */
  onMove: (employee: Employee, managerId?: string) => void;
  onHire: (manager: Employee) => void;
  onRetire: (employee: Employee) => void;
}

/**
 * The chart drawn as boxes, managers above their teams. Teams with teams of their own stand side by side; a team of
 * single employees is stacked below its manager, so the chart stays narrow. Dragging a box onto another is a shortcut
 * for Move To, which opens the same preview; the menu of every box has it too, and the outline does it by keyboard.
 */
export default function OrgChartBoxes({ trees, employees, advice, freezes, provenance, onPoint, onMove, onHire, onRetire }: OrgChartBoxesProps) {
  const { t } = useLocale();
  const [dragged, setDragged] = useState<Employee | null>(null);
  const [over, setOver] = useState<string | null>(null);

  function box(node: OrganizationTreeNode) {
    const { employee } = node;
    const movable = employee.status !== 'Retired';
    const droppable = !!dragged && canDropOn(dragged, employee, employees);
    const health = { employee, advice: advice.get(employee.id) ?? [], freeze: freezes.get(employee.id) };
    const spread = node.reports.some((report) => report.reports.length > 0);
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
          draggable={movable} data-employee-id={employee.id}
          onMouseEnter={() => onPoint(employee)} onFocus={() => onPoint(employee)}
          onDragStart={(event) => { event.dataTransfer.setData(ORG_DRAG_TYPE, employee.id); event.dataTransfer.effectAllowed = 'move'; setDragged(employee); }}
          onDragEnd={() => { setDragged(null); setOver(null); }}
          onDragOver={onDragOver} onDragLeave={() => setOver((current) => (current === employee.id ? null : current))} onDrop={onDrop}>
          <div className="org-box-head">
            <HealthDot {...health} />
            <Link to={employeeHref(employee.id)} className="org-box-name" data-i18n-skip="true">{employee.name}</Link>
            {movable && (
              <ActionMenu id={`org-box-${employee.id}`} triggerLabel={t('Actions for {{name}}', { name: employee.name })} items={[
                { label: 'Move to...', title: 'Choose a new manager. You see the authority it would lose before it moves.', onClick: () => onMove(employee) },
                { label: 'Hire under it', title: 'Hire an employee that reports to this one.', onClick: () => onHire(employee) },
                ...(employee.isBuiltIn ? [] : [{ label: 'Retire', danger: true as const, title: 'Stop giving this employee work. Its record and history stay. You confirm first.', onClick: () => onRetire(employee) }]),
              ]} />
            )}
          </div>
          {jobTitle(employee) && <span className="text-dim org-box-title" data-i18n-skip="true">{employee.title}</span>}
          <DutyBadges duties={employee.duties} />
          <NodeHealth {...health} />
          {movable && node.nextWake && <NextWakeLine next={node.nextWake} className="org-box-provenance text-dim" />}
          <span className="org-box-provenance text-dim">{provenance(employee)}</span>
        </div>
        {node.reports.length > 0 && <ul className={`org-box-reports${spread ? ' is-spread' : ''}`}>{node.reports.map(box)}</ul>}
      </li>
    );
  }

  return <ul className="org-boxes" aria-label={t('Org Chart')}>{trees.map(box)}</ul>;
}
