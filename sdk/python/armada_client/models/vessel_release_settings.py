from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.version_location import VersionLocation


T = TypeVar("T", bound="VesselReleaseSettings")

_WIRE_NAMES = camel_names(
    "VesselId",
    "TenantId",
    "TagPattern",
    "GuardVersions",
    "LastUpdateUtc",
    "Locations",
    "SmokeCommand",
    "ChangelogPath",
)


@_attrs_define
class VesselReleaseSettings:
    """
    Attributes:
        vessel_id (str):
        tenant_id (str):
        tag_pattern (str):
        guard_versions (bool):
        last_update_utc (datetime.datetime):
        locations (list[VersionLocation]):
        smoke_command (None | str | Unset):
        changelog_path (None | str | Unset):
    """

    vessel_id: str
    tenant_id: str
    tag_pattern: str
    guard_versions: bool
    last_update_utc: datetime.datetime
    locations: list[VersionLocation]
    smoke_command: None | str | Unset = UNSET
    changelog_path: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        tenant_id = self.tenant_id

        tag_pattern = self.tag_pattern

        guard_versions = self.guard_versions

        last_update_utc = utc_text(self.last_update_utc)

        locations = []
        for locations_item_data in self.locations:
            locations_item = locations_item_data.to_dict()
            locations.append(locations_item)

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "TenantId": tenant_id,
                "TagPattern": tag_pattern,
                "GuardVersions": guard_versions,
                "LastUpdateUtc": last_update_utc,
                "Locations": locations,
            }
        )
        if smoke_command is not UNSET:
            field_dict["SmokeCommand"] = smoke_command
        if changelog_path is not UNSET:
            field_dict["ChangelogPath"] = changelog_path

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.version_location import VersionLocation  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        tenant_id = d.pop("TenantId")

        tag_pattern = d.pop("TagPattern")

        guard_versions = d.pop("GuardVersions")

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        locations = []
        _locations = d.pop("Locations")
        for locations_item_data in _locations:
            locations_item = VersionLocation.from_dict(locations_item_data)

            locations.append(locations_item)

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

        vessel_release_settings = cls(
            vessel_id=vessel_id,
            tenant_id=tenant_id,
            tag_pattern=tag_pattern,
            guard_versions=guard_versions,
            last_update_utc=last_update_utc,
            locations=locations,
            smoke_command=smoke_command,
            changelog_path=changelog_path,
        )

        vessel_release_settings.additional_properties = d
        return vessel_release_settings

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
