import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { translateTemplate } from '../../i18n/runtime';
import AskDispatchForm from './AskDispatchForm';

vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t }) };
});
vi.mock('armada-ai-client', () => {
  const page = (objects: object[]) => async () => ({ objects, totalRecords: objects.length });
  return {
    listVessels: page([{ id: 'vsl_1', name: 'storefront' }]),
    listPipelines: page([{ id: 'ppl_1', name: 'Reviewed' }]),
    enumerateEmployees: page([{ id: 'emp_d', name: 'DevOps Engineer', duties: ['Operate'] }, { id: 'emp_r', name: 'Peer', duties: ['Operate'], runtimeKind: 'Remote' }]),
  };
});

describe('the dispatch form of a conversation', () => {
  it('sends an image build to the DevOps Engineer that the person chose', async () => {
    const onSubmit = vi.fn();
    render(<AskDispatchForm busy={false} onSubmit={onSubmit} onCancel={() => undefined} />);
    await waitFor(() => expect(screen.getByRole('option', { name: 'DevOps Engineer' })).toBeTruthy());
    expect(screen.queryByRole('option', { name: 'Peer' })).toBeNull();
    fireEvent.change(screen.getByRole('combobox', { name: /Who does the work/ }), { target: { value: 'employee:emp_d' } });
    fireEvent.change(screen.getByPlaceholderText('Mission title'), { target: { value: 'Build the Docker image' } });
    fireEvent.click(screen.getByRole('button', { name: 'Dispatch' }));
    expect(onSubmit).toHaveBeenCalledWith({ title: 'Build the Docker image', vesselId: 'vsl_1', missions: [{ title: 'Build the Docker image', description: 'Build the Docker image', employee: 'emp_d' }] });
  });

  it('still sends a pipeline', async () => {
    const onSubmit = vi.fn();
    render(<AskDispatchForm busy={false} onSubmit={onSubmit} onCancel={() => undefined} />);
    await waitFor(() => expect(screen.getByRole('option', { name: 'Reviewed' })).toBeTruthy());
    fireEvent.change(screen.getByRole('combobox', { name: /Who does the work/ }), { target: { value: 'pipeline:ppl_1' } });
    fireEvent.change(screen.getByPlaceholderText('Mission title'), { target: { value: 'Fix the login' } });
    fireEvent.click(screen.getByRole('button', { name: 'Dispatch' }));
    expect(onSubmit).toHaveBeenCalledWith({ title: 'Fix the login', vesselId: 'vsl_1', missions: [{ title: 'Fix the login', description: 'Fix the login' }], pipelineId: 'ppl_1' });
  });
});
