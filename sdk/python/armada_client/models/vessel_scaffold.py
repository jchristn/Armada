from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.repository_visibility_enum import RepositoryVisibilityEnum
from ..models.vessel_scaffold_state_enum import VesselScaffoldStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="VesselScaffold")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Account",
    "Visibility",
    "FleetId",
    "DefaultBranch",
    "State",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "EmployeeId",
    "LineageId",
    "Template",
    "Description",
    "Instructions",
    "MissionId",
    "RemoteUrl",
    "WebUrl",
    "VesselId",
    "AuthorityItemId",
    "ErrorText",
    "CompletedUtc",
)


@_attrs_define
class VesselScaffold:
    """
    Attributes:
        id (str):
        name (str):
        account (str):
        visibility (RepositoryVisibilityEnum):
        fleet_id (str):
        default_branch (str):
        state (VesselScaffoldStateEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        employee_id (None | str | Unset):
        lineage_id (None | str | Unset):
        template (None | str | Unset):
        description (None | str | Unset):
        instructions (None | str | Unset):
        mission_id (None | str | Unset):
        remote_url (None | str | Unset):
        web_url (None | str | Unset):
        vessel_id (None | str | Unset):
        authority_item_id (None | str | Unset):
        error_text (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    name: str
    account: str
    visibility: RepositoryVisibilityEnum
    fleet_id: str
    default_branch: str
    state: VesselScaffoldStateEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    template: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    instructions: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    remote_url: None | str | Unset = UNSET
    web_url: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    authority_item_id: None | str | Unset = UNSET
    error_text: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        account = self.account

        visibility = self.visibility.value

        fleet_id = self.fleet_id

        default_branch = self.default_branch

        state = self.state.value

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

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        template: None | str | Unset
        if isinstance(self.template, Unset):
            template = UNSET
        else:
            template = self.template

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        instructions: None | str | Unset
        if isinstance(self.instructions, Unset):
            instructions = UNSET
        else:
            instructions = self.instructions

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        remote_url: None | str | Unset
        if isinstance(self.remote_url, Unset):
            remote_url = UNSET
        else:
            remote_url = self.remote_url

        web_url: None | str | Unset
        if isinstance(self.web_url, Unset):
            web_url = UNSET
        else:
            web_url = self.web_url

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        authority_item_id: None | str | Unset
        if isinstance(self.authority_item_id, Unset):
            authority_item_id = UNSET
        else:
            authority_item_id = self.authority_item_id

        error_text: None | str | Unset
        if isinstance(self.error_text, Unset):
            error_text = UNSET
        else:
            error_text = self.error_text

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
                "Name": name,
                "Account": account,
                "Visibility": visibility,
                "FleetId": fleet_id,
                "DefaultBranch": default_branch,
                "State": state,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if template is not UNSET:
            field_dict["Template"] = template
        if description is not UNSET:
            field_dict["Description"] = description
        if instructions is not UNSET:
            field_dict["Instructions"] = instructions
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if remote_url is not UNSET:
            field_dict["RemoteUrl"] = remote_url
        if web_url is not UNSET:
            field_dict["WebUrl"] = web_url
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if authority_item_id is not UNSET:
            field_dict["AuthorityItemId"] = authority_item_id
        if error_text is not UNSET:
            field_dict["ErrorText"] = error_text
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        account = d.pop("Account")

        visibility = RepositoryVisibilityEnum(d.pop("Visibility"))

        fleet_id = d.pop("FleetId")

        default_branch = d.pop("DefaultBranch")

        state = VesselScaffoldStateEnum(d.pop("State"))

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

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_template(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template = _parse_template(d.pop("Template", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        instructions = _parse_instructions(d.pop("Instructions", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_remote_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        remote_url = _parse_remote_url(d.pop("RemoteUrl", UNSET))

        def _parse_web_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        web_url = _parse_web_url(d.pop("WebUrl", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_authority_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        authority_item_id = _parse_authority_item_id(d.pop("AuthorityItemId", UNSET))

        def _parse_error_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_text = _parse_error_text(d.pop("ErrorText", UNSET))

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

        vessel_scaffold = cls(
            id=id,
            name=name,
            account=account,
            visibility=visibility,
            fleet_id=fleet_id,
            default_branch=default_branch,
            state=state,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            employee_id=employee_id,
            lineage_id=lineage_id,
            template=template,
            description=description,
            instructions=instructions,
            mission_id=mission_id,
            remote_url=remote_url,
            web_url=web_url,
            vessel_id=vessel_id,
            authority_item_id=authority_item_id,
            error_text=error_text,
            completed_utc=completed_utc,
        )

        vessel_scaffold.additional_properties = d
        return vessel_scaffold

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
