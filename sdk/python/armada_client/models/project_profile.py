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
    from ..models.employee_override import EmployeeOverride


T = TypeVar("T", bound="ProjectProfile")

_WIRE_NAMES = camel_names(
    "Id",
    "OwnershipScope",
    "Name",
    "Scope",
    "IsDefault",
    "Active",
    "EmployeeOverrides",
    "Skills",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "Description",
    "FleetId",
    "VesselId",
    "DefaultPipelineId",
    "WorkflowProfileId",
)


@_attrs_define
class ProjectProfile:
    """
    Attributes:
        id (str):
        ownership_scope (ScopeEnum):
        name (str):
        scope (ProjectProfileScopeEnum):
        is_default (bool):
        active (bool):
        employee_overrides (list[EmployeeOverride]):
        skills (list[str]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        description (None | str | Unset):
        fleet_id (None | str | Unset):
        vessel_id (None | str | Unset):
        default_pipeline_id (None | str | Unset):
        workflow_profile_id (None | str | Unset):
    """

    id: str
    ownership_scope: ScopeEnum
    name: str
    scope: ProjectProfileScopeEnum
    is_default: bool
    active: bool
    employee_overrides: list[EmployeeOverride]
    skills: list[str]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    default_pipeline_id: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        ownership_scope = self.ownership_scope.value

        name = self.name

        scope = self.scope.value

        is_default = self.is_default

        active = self.active

        employee_overrides = []
        for employee_overrides_item_data in self.employee_overrides:
            employee_overrides_item = employee_overrides_item_data.to_dict()
            employee_overrides.append(employee_overrides_item)

        skills = self.skills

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "OwnershipScope": ownership_scope,
                "Name": name,
                "Scope": scope,
                "IsDefault": is_default,
                "Active": active,
                "EmployeeOverrides": employee_overrides,
                "Skills": skills,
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
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if default_pipeline_id is not UNSET:
            field_dict["DefaultPipelineId"] = default_pipeline_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_override import EmployeeOverride  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        ownership_scope = ScopeEnum(d.pop("OwnershipScope"))

        name = d.pop("Name")

        scope = ProjectProfileScopeEnum(d.pop("Scope"))

        is_default = d.pop("IsDefault")

        active = d.pop("Active")

        employee_overrides = []
        _employee_overrides = d.pop("EmployeeOverrides")
        for employee_overrides_item_data in _employee_overrides:
            employee_overrides_item = EmployeeOverride.from_dict(employee_overrides_item_data)

            employee_overrides.append(employee_overrides_item)

        skills = cast(list[str], d.pop("Skills"))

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

        project_profile = cls(
            id=id,
            ownership_scope=ownership_scope,
            name=name,
            scope=scope,
            is_default=is_default,
            active=active,
            employee_overrides=employee_overrides,
            skills=skills,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            description=description,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
            default_pipeline_id=default_pipeline_id,
            workflow_profile_id=workflow_profile_id,
        )

        project_profile.additional_properties = d
        return project_profile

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
