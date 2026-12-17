from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_status_enum import MissionStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="MissionLandingResult")

_WIRE_NAMES = camel_names(
    "Status",
    "MissionId",
    "MissionStatus",
)


@_attrs_define
class MissionLandingResult:
    """
    Attributes:
        status (str):
        mission_id (str):
        mission_status (MissionStatusEnum | None | Unset):
    """

    status: str
    mission_id: str
    mission_status: MissionStatusEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status

        mission_id = self.mission_id

        mission_status: None | str | Unset
        if isinstance(self.mission_status, Unset):
            mission_status = UNSET
        elif isinstance(self.mission_status, MissionStatusEnum):
            mission_status = self.mission_status.value
        else:
            mission_status = self.mission_status

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "MissionId": mission_id,
            }
        )
        if mission_status is not UNSET:
            field_dict["MissionStatus"] = mission_status

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = d.pop("Status")

        mission_id = d.pop("MissionId")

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

        mission_landing_result = cls(
            status=status,
            mission_id=mission_id,
            mission_status=mission_status,
        )

        mission_landing_result.additional_properties = d
        return mission_landing_result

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
