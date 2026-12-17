from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.check_run_type_enum import CheckRunTypeEnum
from ..models.scope_enum import ScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.runbook_parameter_input import RunbookParameterInput
    from ..models.runbook_step_input import RunbookStepInput


T = TypeVar("T", bound="RunbookUpsertRequest")

_WIRE_NAMES = camel_names(
    "FileName",
    "Title",
    "Description",
    "WorkflowProfileId",
    "EnvironmentId",
    "EnvironmentName",
    "DefaultCheckType",
    "Parameters",
    "Steps",
    "OverviewMarkdown",
    "Active",
    "Scope",
)


@_attrs_define
class RunbookUpsertRequest:
    """
    Attributes:
        file_name (None | str | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        environment_id (None | str | Unset):
        environment_name (None | str | Unset):
        default_check_type (CheckRunTypeEnum | None | Unset):
        parameters (list[RunbookParameterInput] | None | Unset):
        steps (list[RunbookStepInput] | None | Unset):
        overview_markdown (None | str | Unset):
        active (bool | None | Unset):
        scope (None | ScopeEnum | Unset):
    """

    file_name: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    environment_id: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    default_check_type: CheckRunTypeEnum | None | Unset = UNSET
    parameters: list[RunbookParameterInput] | None | Unset = UNSET
    steps: list[RunbookStepInput] | None | Unset = UNSET
    overview_markdown: None | str | Unset = UNSET
    active: bool | None | Unset = UNSET
    scope: None | ScopeEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        file_name: None | str | Unset
        if isinstance(self.file_name, Unset):
            file_name = UNSET
        else:
            file_name = self.file_name

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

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

        parameters: list[dict[str, Any]] | None | Unset
        if isinstance(self.parameters, Unset):
            parameters = UNSET
        elif isinstance(self.parameters, list):
            parameters = []
            for parameters_type_0_item_data in self.parameters:
                parameters_type_0_item = parameters_type_0_item_data.to_dict()
                parameters.append(parameters_type_0_item)

        else:
            parameters = self.parameters

        steps: list[dict[str, Any]] | None | Unset
        if isinstance(self.steps, Unset):
            steps = UNSET
        elif isinstance(self.steps, list):
            steps = []
            for steps_type_0_item_data in self.steps:
                steps_type_0_item = steps_type_0_item_data.to_dict()
                steps.append(steps_type_0_item)

        else:
            steps = self.steps

        overview_markdown: None | str | Unset
        if isinstance(self.overview_markdown, Unset):
            overview_markdown = UNSET
        else:
            overview_markdown = self.overview_markdown

        active: bool | None | Unset
        if isinstance(self.active, Unset):
            active = UNSET
        else:
            active = self.active

        scope: None | str | Unset
        if isinstance(self.scope, Unset):
            scope = UNSET
        elif isinstance(self.scope, ScopeEnum):
            scope = self.scope.value
        else:
            scope = self.scope

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if file_name is not UNSET:
            field_dict["FileName"] = file_name
        if title is not UNSET:
            field_dict["Title"] = title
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
        if parameters is not UNSET:
            field_dict["Parameters"] = parameters
        if steps is not UNSET:
            field_dict["Steps"] = steps
        if overview_markdown is not UNSET:
            field_dict["OverviewMarkdown"] = overview_markdown
        if active is not UNSET:
            field_dict["Active"] = active
        if scope is not UNSET:
            field_dict["Scope"] = scope

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runbook_parameter_input import RunbookParameterInput  # noqa: PLC0415
        from ..models.runbook_step_input import RunbookStepInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_file_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        file_name = _parse_file_name(d.pop("FileName", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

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

        def _parse_parameters(data: object) -> list[RunbookParameterInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                parameters_type_0 = []
                _parameters_type_0 = data
                for parameters_type_0_item_data in _parameters_type_0:
                    parameters_type_0_item = RunbookParameterInput.from_dict(parameters_type_0_item_data)

                    parameters_type_0.append(parameters_type_0_item)

                return parameters_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[RunbookParameterInput] | None | Unset, data)

        parameters = _parse_parameters(d.pop("Parameters", UNSET))

        def _parse_steps(data: object) -> list[RunbookStepInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                steps_type_0 = []
                _steps_type_0 = data
                for steps_type_0_item_data in _steps_type_0:
                    steps_type_0_item = RunbookStepInput.from_dict(steps_type_0_item_data)

                    steps_type_0.append(steps_type_0_item)

                return steps_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[RunbookStepInput] | None | Unset, data)

        steps = _parse_steps(d.pop("Steps", UNSET))

        def _parse_overview_markdown(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        overview_markdown = _parse_overview_markdown(d.pop("OverviewMarkdown", UNSET))

        def _parse_active(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        active = _parse_active(d.pop("Active", UNSET))

        def _parse_scope(data: object) -> None | ScopeEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                scope_type_0 = ScopeEnum(data)

                return scope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ScopeEnum | Unset, data)

        scope = _parse_scope(d.pop("Scope", UNSET))

        runbook_upsert_request = cls(
            file_name=file_name,
            title=title,
            description=description,
            workflow_profile_id=workflow_profile_id,
            environment_id=environment_id,
            environment_name=environment_name,
            default_check_type=default_check_type,
            parameters=parameters,
            steps=steps,
            overview_markdown=overview_markdown,
            active=active,
            scope=scope,
        )

        runbook_upsert_request.additional_properties = d
        return runbook_upsert_request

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
