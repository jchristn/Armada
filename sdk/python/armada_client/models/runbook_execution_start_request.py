from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.check_run_type_enum import CheckRunTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.runbook_execution_start_request_parameter_values_type_0 import (
        RunbookExecutionStartRequestParameterValuesType0,
    )


T = TypeVar("T", bound="RunbookExecutionStartRequest")

_WIRE_NAMES = camel_names(
    "Title",
    "WorkflowProfileId",
    "EnvironmentId",
    "EnvironmentName",
    "CheckType",
    "ParameterValues",
    "DeploymentId",
    "IncidentId",
    "Notes",
)


@_attrs_define
class RunbookExecutionStartRequest:
    """
    Attributes:
        title (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        environment_id (None | str | Unset):
        environment_name (None | str | Unset):
        check_type (CheckRunTypeEnum | None | Unset):
        parameter_values (None | RunbookExecutionStartRequestParameterValuesType0 | Unset):
        deployment_id (None | str | Unset):
        incident_id (None | str | Unset):
        notes (None | str | Unset):
    """

    title: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    environment_id: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    check_type: CheckRunTypeEnum | None | Unset = UNSET
    parameter_values: None | RunbookExecutionStartRequestParameterValuesType0 | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    incident_id: None | str | Unset = UNSET
    notes: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.runbook_execution_start_request_parameter_values_type_0 import (
            RunbookExecutionStartRequestParameterValuesType0,  # noqa: PLC0415
        )

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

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

        parameter_values: dict[str, Any] | None | Unset
        if isinstance(self.parameter_values, Unset):
            parameter_values = UNSET
        elif isinstance(self.parameter_values, RunbookExecutionStartRequestParameterValuesType0):
            parameter_values = self.parameter_values.to_dict()
        else:
            parameter_values = self.parameter_values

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if title is not UNSET:
            field_dict["Title"] = title
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if environment_id is not UNSET:
            field_dict["EnvironmentId"] = environment_id
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if check_type is not UNSET:
            field_dict["CheckType"] = check_type
        if parameter_values is not UNSET:
            field_dict["ParameterValues"] = parameter_values
        if deployment_id is not UNSET:
            field_dict["DeploymentId"] = deployment_id
        if incident_id is not UNSET:
            field_dict["IncidentId"] = incident_id
        if notes is not UNSET:
            field_dict["Notes"] = notes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runbook_execution_start_request_parameter_values_type_0 import (
            RunbookExecutionStartRequestParameterValuesType0,  # noqa: PLC0415
        )

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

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

        def _parse_parameter_values(data: object) -> None | RunbookExecutionStartRequestParameterValuesType0 | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                parameter_values_type_0 = RunbookExecutionStartRequestParameterValuesType0.from_dict(data)

                return parameter_values_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RunbookExecutionStartRequestParameterValuesType0 | Unset, data)

        parameter_values = _parse_parameter_values(d.pop("ParameterValues", UNSET))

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

        runbook_execution_start_request = cls(
            title=title,
            workflow_profile_id=workflow_profile_id,
            environment_id=environment_id,
            environment_name=environment_name,
            check_type=check_type,
            parameter_values=parameter_values,
            deployment_id=deployment_id,
            incident_id=incident_id,
            notes=notes,
        )

        runbook_execution_start_request.additional_properties = d
        return runbook_execution_start_request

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
