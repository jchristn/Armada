from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.project_profile_scope_enum import ProjectProfileScopeEnum
from ..models.scope_enum import ScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.employee_override_input import EmployeeOverrideInput


T = TypeVar("T", bound="ProjectProfileInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "OwnershipScope",
    "Name",
    "Description",
    "Scope",
    "FleetId",
    "VesselId",
    "IsDefault",
    "Active",
    "DefaultPipelineId",
    "WorkflowProfileId",
    "EmployeeOverrides",
    "Skills",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class ProjectProfileInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        ownership_scope (ScopeEnum | Unset):
        name (str | Unset):
        description (None | str | Unset):
        scope (ProjectProfileScopeEnum | Unset):
        fleet_id (None | str | Unset):
        vessel_id (None | str | Unset):
        is_default (bool | Unset):
        active (bool | Unset):
        default_pipeline_id (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        employee_overrides (list[EmployeeOverrideInput] | Unset):
        skills (list[str] | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    ownership_scope: ScopeEnum | Unset = UNSET
    name: str | Unset = UNSET
    description: None | str | Unset = UNSET
    scope: ProjectProfileScopeEnum | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    is_default: bool | Unset = UNSET
    active: bool | Unset = UNSET
    default_pipeline_id: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    employee_overrides: list[EmployeeOverrideInput] | Unset = UNSET
    skills: list[str] | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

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

        ownership_scope: str | Unset = UNSET
        if not isinstance(self.ownership_scope, Unset):
            ownership_scope = self.ownership_scope.value

        name = self.name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        scope: str | Unset = UNSET
        if not isinstance(self.scope, Unset):
            scope = self.scope.value

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        is_default = self.is_default

        active = self.active

        default_pipeline_id: None | str | Unset
        if isinstance(self.default_pipeline_id, Unset):
            default_pipeline_id = UNSET
        else:
            default_pipeline_id = self.default_pipeline_id

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

        employee_overrides: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.employee_overrides, Unset):
            employee_overrides = []
            for employee_overrides_item_data in self.employee_overrides:
                employee_overrides_item = employee_overrides_item_data.to_dict()
                employee_overrides.append(employee_overrides_item)

        skills: list[str] | Unset = UNSET
        if not isinstance(self.skills, Unset):
            skills = self.skills

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if ownership_scope is not UNSET:
            field_dict["OwnershipScope"] = ownership_scope
        if name is not UNSET:
            field_dict["Name"] = name
        if description is not UNSET:
            field_dict["Description"] = description
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if is_default is not UNSET:
            field_dict["IsDefault"] = is_default
        if active is not UNSET:
            field_dict["Active"] = active
        if default_pipeline_id is not UNSET:
            field_dict["DefaultPipelineId"] = default_pipeline_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if employee_overrides is not UNSET:
            field_dict["EmployeeOverrides"] = employee_overrides
        if skills is not UNSET:
            field_dict["Skills"] = skills
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_override_input import EmployeeOverrideInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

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

        _ownership_scope = d.pop("OwnershipScope", UNSET)
        ownership_scope: ScopeEnum | Unset
        if isinstance(_ownership_scope, Unset):
            ownership_scope = UNSET
        else:
            ownership_scope = ScopeEnum(_ownership_scope)

        name = d.pop("Name", UNSET)

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        _scope = d.pop("Scope", UNSET)
        scope: ProjectProfileScopeEnum | Unset
        if isinstance(_scope, Unset):
            scope = UNSET
        else:
            scope = ProjectProfileScopeEnum(_scope)

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        is_default = d.pop("IsDefault", UNSET)

        active = d.pop("Active", UNSET)

        def _parse_default_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default_pipeline_id = _parse_default_pipeline_id(d.pop("DefaultPipelineId", UNSET))

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

        _employee_overrides = d.pop("EmployeeOverrides", UNSET)
        employee_overrides: list[EmployeeOverrideInput] | Unset = UNSET
        if _employee_overrides is not UNSET:
            employee_overrides = []
            for employee_overrides_item_data in _employee_overrides:
                employee_overrides_item = EmployeeOverrideInput.from_dict(employee_overrides_item_data)

                employee_overrides.append(employee_overrides_item)

        skills = cast(list[str], d.pop("Skills", UNSET))

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        project_profile_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            ownership_scope=ownership_scope,
            name=name,
            description=description,
            scope=scope,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
            is_default=is_default,
            active=active,
            default_pipeline_id=default_pipeline_id,
            workflow_profile_id=workflow_profile_id,
            employee_overrides=employee_overrides,
            skills=skills,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        project_profile_input.additional_properties = d
        return project_profile_input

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
