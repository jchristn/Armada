from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.check_run_type_enum import CheckRunTypeEnum
from ..models.runbook_execution_status_enum import RunbookExecutionStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.runbook_execution_parameter_values import RunbookExecutionParameterValues
    from ..models.runbook_execution_step_notes import RunbookExecutionStepNotes


T = TypeVar("T", bound="RunbookExecution")

_WIRE_NAMES = camel_names(
    "Id",
    "RunbookId",
    "PlaybookId",
    "Title",
    "Status",
    "ParameterValues",
    "CompletedStepIds",
    "StepNotes",
    "StartedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "WorkflowProfileId",
    "EnvironmentId",
    "EnvironmentName",
    "CheckType",
    "DeploymentId",
    "IncidentId",
    "Notes",
    "CompletedUtc",
)


@_attrs_define
class RunbookExecution:
    """
    Attributes:
        id (str):
        runbook_id (str):
        playbook_id (str):
        title (str):
        status (RunbookExecutionStatusEnum):
        parameter_values (RunbookExecutionParameterValues):
        completed_step_ids (list[str]):
        step_notes (RunbookExecutionStepNotes):
        started_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        environment_id (None | str | Unset):
        environment_name (None | str | Unset):
        check_type (CheckRunTypeEnum | None | Unset):
        deployment_id (None | str | Unset):
        incident_id (None | str | Unset):
        notes (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    runbook_id: str
    playbook_id: str
    title: str
    status: RunbookExecutionStatusEnum
    parameter_values: RunbookExecutionParameterValues
    completed_step_ids: list[str]
    step_notes: RunbookExecutionStepNotes
    started_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    environment_id: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    check_type: CheckRunTypeEnum | None | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    incident_id: None | str | Unset = UNSET
    notes: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        runbook_id = self.runbook_id

        playbook_id = self.playbook_id

        title = self.title

        status = self.status.value

        parameter_values = self.parameter_values.to_dict()

        completed_step_ids = self.completed_step_ids

        step_notes = self.step_notes.to_dict()

        started_utc = utc_text(self.started_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

        environment_id: None | str | Unset
        if isinstance(self.environment_id, Unset):
            environment_id = UNSET
        else:
            environment_id = self.environment_id

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

        check_type: None | str | Unset
        if isinstance(self.check_type, Unset):
            check_type = UNSET
        elif isinstance(self.check_type, CheckRunTypeEnum):
            check_type = self.check_type.value
        else:
            check_type = self.check_type

        deployment_id: None | str | Unset
        if isinstance(self.deployment_id, Unset):
            deployment_id = UNSET
        else:
            deployment_id = self.deployment_id

        incident_id: None | str | Unset
        if isinstance(self.incident_id, Unset):
            incident_id = UNSET
        else:
            incident_id = self.incident_id

        notes: None | str | Unset
        if isinstance(self.notes, Unset):
            notes = UNSET
        else:
            notes = self.notes

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "RunbookId": runbook_id,
                "PlaybookId": playbook_id,
                "Title": title,
                "Status": status,
                "ParameterValues": parameter_values,
                "CompletedStepIds": completed_step_ids,
                "StepNotes": step_notes,
                "StartedUtc": started_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if environment_id is not UNSET:
            field_dict["EnvironmentId"] = environment_id
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if check_type is not UNSET:
            field_dict["CheckType"] = check_type
        if deployment_id is not UNSET:
            field_dict["DeploymentId"] = deployment_id
        if incident_id is not UNSET:
            field_dict["IncidentId"] = incident_id
        if notes is not UNSET:
            field_dict["Notes"] = notes
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runbook_execution_parameter_values import RunbookExecutionParameterValues  # noqa: PLC0415
        from ..models.runbook_execution_step_notes import RunbookExecutionStepNotes  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        runbook_id = d.pop("RunbookId")

        playbook_id = d.pop("PlaybookId")

        title = d.pop("Title")

        status = RunbookExecutionStatusEnum(d.pop("Status"))

        parameter_values = RunbookExecutionParameterValues.from_dict(d.pop("ParameterValues"))

        completed_step_ids = cast(list[str], d.pop("CompletedStepIds"))

        step_notes = RunbookExecutionStepNotes.from_dict(d.pop("StepNotes"))

        started_utc = datetime.datetime.fromisoformat(d.pop("StartedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

        def _parse_environment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_id = _parse_environment_id(d.pop("EnvironmentId", UNSET))

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

        def _parse_check_type(data: object) -> CheckRunTypeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                check_type_type_0 = CheckRunTypeEnum(data)

                return check_type_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunTypeEnum | None | Unset, data)

        check_type = _parse_check_type(d.pop("CheckType", UNSET))

        def _parse_deployment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_id = _parse_deployment_id(d.pop("DeploymentId", UNSET))

        def _parse_incident_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        incident_id = _parse_incident_id(d.pop("IncidentId", UNSET))

        def _parse_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        notes = _parse_notes(d.pop("Notes", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        runbook_execution = cls(
            id=id,
            runbook_id=runbook_id,
            playbook_id=playbook_id,
            title=title,
            status=status,
            parameter_values=parameter_values,
            completed_step_ids=completed_step_ids,
            step_notes=step_notes,
            started_utc=started_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            workflow_profile_id=workflow_profile_id,
            environment_id=environment_id,
            environment_name=environment_name,
            check_type=check_type,
            deployment_id=deployment_id,
            incident_id=incident_id,
            notes=notes,
            completed_utc=completed_utc,
        )

        runbook_execution.additional_properties = d
        return runbook_execution

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
