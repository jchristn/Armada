from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.check_run_type_enum import CheckRunTypeEnum
from ..models.scope_enum import ScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.runbook_parameter import RunbookParameter
    from ..models.runbook_step import RunbookStep


T = TypeVar("T", bound="Runbook")

_WIRE_NAMES = camel_names(
    "Id",
    "PlaybookId",
    "Scope",
    "FileName",
    "Title",
    "Parameters",
    "Steps",
    "OmittedParameterCount",
    "OmittedStepCount",
    "OverviewMarkdown",
    "Active",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "Description",
    "WorkflowProfileId",
    "EnvironmentId",
    "EnvironmentName",
    "DefaultCheckType",
)


@_attrs_define
class Runbook:
    """
    Attributes:
        id (str):
        playbook_id (str):
        scope (ScopeEnum):
        file_name (str):
        title (str):
        parameters (list[RunbookParameter]):
        steps (list[RunbookStep]):
        omitted_parameter_count (int):
        omitted_step_count (int):
        overview_markdown (str):
        active (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        description (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        environment_id (None | str | Unset):
        environment_name (None | str | Unset):
        default_check_type (CheckRunTypeEnum | None | Unset):
    """

    id: str
    playbook_id: str
    scope: ScopeEnum
    file_name: str
    title: str
    parameters: list[RunbookParameter]
    steps: list[RunbookStep]
    omitted_parameter_count: int
    omitted_step_count: int
    overview_markdown: str
    active: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    environment_id: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    default_check_type: CheckRunTypeEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        playbook_id = self.playbook_id

        scope = self.scope.value

        file_name = self.file_name

        title = self.title

        parameters = []
        for parameters_item_data in self.parameters:
            parameters_item = parameters_item_data.to_dict()
            parameters.append(parameters_item)

        steps = []
        for steps_item_data in self.steps:
            steps_item = steps_item_data.to_dict()
            steps.append(steps_item)

        omitted_parameter_count = self.omitted_parameter_count

        omitted_step_count = self.omitted_step_count

        overview_markdown = self.overview_markdown

        active = self.active

        created_utc = utc_text(self.created_utc)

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

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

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

        default_check_type: None | str | Unset
        if isinstance(self.default_check_type, Unset):
            default_check_type = UNSET
        elif isinstance(self.default_check_type, CheckRunTypeEnum):
            default_check_type = self.default_check_type.value
        else:
            default_check_type = self.default_check_type

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "PlaybookId": playbook_id,
                "Scope": scope,
                "FileName": file_name,
                "Title": title,
                "Parameters": parameters,
                "Steps": steps,
                "OmittedParameterCount": omitted_parameter_count,
                "OmittedStepCount": omitted_step_count,
                "OverviewMarkdown": overview_markdown,
                "Active": active,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if description is not UNSET:
            field_dict["Description"] = description
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if environment_id is not UNSET:
            field_dict["EnvironmentId"] = environment_id
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if default_check_type is not UNSET:
            field_dict["DefaultCheckType"] = default_check_type

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runbook_parameter import RunbookParameter  # noqa: PLC0415
        from ..models.runbook_step import RunbookStep  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        playbook_id = d.pop("PlaybookId")

        scope = ScopeEnum(d.pop("Scope"))

        file_name = d.pop("FileName")

        title = d.pop("Title")

        parameters = []
        _parameters = d.pop("Parameters")
        for parameters_item_data in _parameters:
            parameters_item = RunbookParameter.from_dict(parameters_item_data)

            parameters.append(parameters_item)

        steps = []
        _steps = d.pop("Steps")
        for steps_item_data in _steps:
            steps_item = RunbookStep.from_dict(steps_item_data)

            steps.append(steps_item)

        omitted_parameter_count = d.pop("OmittedParameterCount")

        omitted_step_count = d.pop("OmittedStepCount")

        overview_markdown = d.pop("OverviewMarkdown")

        active = d.pop("Active")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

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

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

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

        def _parse_default_check_type(data: object) -> CheckRunTypeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                default_check_type_type_0 = CheckRunTypeEnum(data)

                return default_check_type_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunTypeEnum | None | Unset, data)

        default_check_type = _parse_default_check_type(d.pop("DefaultCheckType", UNSET))

        runbook = cls(
            id=id,
            playbook_id=playbook_id,
            scope=scope,
            file_name=file_name,
            title=title,
            parameters=parameters,
            steps=steps,
            omitted_parameter_count=omitted_parameter_count,
            omitted_step_count=omitted_step_count,
            overview_markdown=overview_markdown,
            active=active,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            description=description,
            workflow_profile_id=workflow_profile_id,
            environment_id=environment_id,
            environment_name=environment_name,
            default_check_type=default_check_type,
        )

        runbook.additional_properties = d
        return runbook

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
