from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.version_location_input import VersionLocationInput


T = TypeVar("T", bound="VesselReleaseSettingsInput")

_WIRE_NAMES = camel_names(
    "VesselId",
    "TenantId",
    "TagPattern",
    "SmokeCommand",
    "ChangelogPath",
    "GuardVersions",
    "LastUpdateUtc",
    "Locations",
)


@_attrs_define
class VesselReleaseSettingsInput:
    """
    Attributes:
        vessel_id (str | Unset):
        tenant_id (str | Unset):
        tag_pattern (str | Unset):
        smoke_command (None | str | Unset):
        changelog_path (None | str | Unset):
        guard_versions (bool | Unset):
        last_update_utc (datetime.datetime | Unset):
        locations (list[VersionLocationInput] | Unset):
    """

    vessel_id: str | Unset = UNSET
    tenant_id: str | Unset = UNSET
    tag_pattern: str | Unset = UNSET
    smoke_command: None | str | Unset = UNSET
    changelog_path: None | str | Unset = UNSET
    guard_versions: bool | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    locations: list[VersionLocationInput] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        tenant_id = self.tenant_id

        tag_pattern = self.tag_pattern

        smoke_command: None | str | Unset
        if isinstance(self.smoke_command, Unset):
            smoke_command = UNSET
        else:
            smoke_command = self.smoke_command

        changelog_path: None | str | Unset
        if isinstance(self.changelog_path, Unset):
            changelog_path = UNSET
        else:
            changelog_path = self.changelog_path

        guard_versions = self.guard_versions

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        locations: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.locations, Unset):
            locations = []
            for locations_item_data in self.locations:
                locations_item = locations_item_data.to_dict()
                locations.append(locations_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if tag_pattern is not UNSET:
            field_dict["TagPattern"] = tag_pattern
        if smoke_command is not UNSET:
            field_dict["SmokeCommand"] = smoke_command
        if changelog_path is not UNSET:
            field_dict["ChangelogPath"] = changelog_path
        if guard_versions is not UNSET:
            field_dict["GuardVersions"] = guard_versions
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc
        if locations is not UNSET:
            field_dict["Locations"] = locations

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.version_location_input import VersionLocationInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId", UNSET)

        tenant_id = d.pop("TenantId", UNSET)

        tag_pattern = d.pop("TagPattern", UNSET)

        def _parse_smoke_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        smoke_command = _parse_smoke_command(d.pop("SmokeCommand", UNSET))

        def _parse_changelog_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        changelog_path = _parse_changelog_path(d.pop("ChangelogPath", UNSET))

        guard_versions = d.pop("GuardVersions", UNSET)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        _locations = d.pop("Locations", UNSET)
        locations: list[VersionLocationInput] | Unset = UNSET
        if _locations is not UNSET:
            locations = []
            for locations_item_data in _locations:
                locations_item = VersionLocationInput.from_dict(locations_item_data)

                locations.append(locations_item)

        vessel_release_settings_input = cls(
            vessel_id=vessel_id,
            tenant_id=tenant_id,
            tag_pattern=tag_pattern,
            smoke_command=smoke_command,
            changelog_path=changelog_path,
            guard_versions=guard_versions,
            last_update_utc=last_update_utc,
            locations=locations,
        )

        vessel_release_settings_input.additional_properties = d
        return vessel_release_settings_input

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
