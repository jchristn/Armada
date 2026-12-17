from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_status_enum import MissionStatusEnum
from ..models.vessel_cleanup_disposition_enum import VesselCleanupDispositionEnum
from ..models.vessel_cleanup_resource_type_enum import VesselCleanupResourceTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselCleanupResource")

_WIRE_NAMES = camel_names(
    "Key",
    "ResourceType",
    "Disposition",
    "Reason",
    "Identity",
    "Path",
    "BranchName",
    "RepositoryPath",
    "HarborId",
    "DockId",
    "MissionId",
    "MissionStatus",
    "VoyageId",
    "CaptainId",
    "SizeBytes",
)


@_attrs_define
class VesselCleanupResource:
    """
    Attributes:
        key (str):
        resource_type (VesselCleanupResourceTypeEnum):
        disposition (VesselCleanupDispositionEnum):
        reason (str):
        identity (str):
        path (None | str | Unset):
        branch_name (None | str | Unset):
        repository_path (None | str | Unset):
        harbor_id (None | str | Unset):
        dock_id (None | str | Unset):
        mission_id (None | str | Unset):
        mission_status (MissionStatusEnum | None | Unset):
        voyage_id (None | str | Unset):
        captain_id (None | str | Unset):
        size_bytes (int | None | Unset):
    """

    key: str
    resource_type: VesselCleanupResourceTypeEnum
    disposition: VesselCleanupDispositionEnum
    reason: str
    identity: str
    path: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    repository_path: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    dock_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    mission_status: MissionStatusEnum | None | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    size_bytes: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        key = self.key

        resource_type = self.resource_type.value

        disposition = self.disposition.value

        reason = self.reason

        identity = self.identity

        path: None | str | Unset
        if isinstance(self.path, Unset):
            path = UNSET
        else:
            path = self.path

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        repository_path: None | str | Unset
        if isinstance(self.repository_path, Unset):
            repository_path = UNSET
        else:
            repository_path = self.repository_path

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        dock_id: None | str | Unset
        if isinstance(self.dock_id, Unset):
            dock_id = UNSET
        else:
            dock_id = self.dock_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        mission_status: None | str | Unset
        if isinstance(self.mission_status, Unset):
            mission_status = UNSET
        elif isinstance(self.mission_status, MissionStatusEnum):
            mission_status = self.mission_status.value
        else:
            mission_status = self.mission_status

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        size_bytes: int | None | Unset
        if isinstance(self.size_bytes, Unset):
            size_bytes = UNSET
        else:
            size_bytes = self.size_bytes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Key": key,
                "ResourceType": resource_type,
                "Disposition": disposition,
                "Reason": reason,
                "Identity": identity,
            }
        )
        if path is not UNSET:
            field_dict["Path"] = path
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if repository_path is not UNSET:
            field_dict["RepositoryPath"] = repository_path
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if dock_id is not UNSET:
            field_dict["DockId"] = dock_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if mission_status is not UNSET:
            field_dict["MissionStatus"] = mission_status
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if size_bytes is not UNSET:
            field_dict["SizeBytes"] = size_bytes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        key = d.pop("Key")

        resource_type = VesselCleanupResourceTypeEnum(d.pop("ResourceType"))

        disposition = VesselCleanupDispositionEnum(d.pop("Disposition"))

        reason = d.pop("Reason")

        identity = d.pop("Identity")

        def _parse_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        path = _parse_path(d.pop("Path", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_repository_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        repository_path = _parse_repository_path(d.pop("RepositoryPath", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_dock_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dock_id = _parse_dock_id(d.pop("DockId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_mission_status(data: object) -> MissionStatusEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                mission_status_type_0 = MissionStatusEnum(data)

                return mission_status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionStatusEnum | None | Unset, data)

        mission_status = _parse_mission_status(d.pop("MissionStatus", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_size_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        size_bytes = _parse_size_bytes(d.pop("SizeBytes", UNSET))

        vessel_cleanup_resource = cls(
            key=key,
            resource_type=resource_type,
            disposition=disposition,
            reason=reason,
            identity=identity,
            path=path,
            branch_name=branch_name,
            repository_path=repository_path,
            harbor_id=harbor_id,
            dock_id=dock_id,
            mission_id=mission_id,
            mission_status=mission_status,
            voyage_id=voyage_id,
            captain_id=captain_id,
            size_bytes=size_bytes,
        )

        vessel_cleanup_resource.additional_properties = d
        return vessel_cleanup_resource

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
