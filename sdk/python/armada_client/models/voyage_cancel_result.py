from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.continuing_mission import ContinuingMission
    from ..models.voyage import Voyage


T = TypeVar("T", bound="VoyageCancelResult")

_WIRE_NAMES = camel_names(
    "Voyage",
    "CancelledMissions",
    "NotCancelledMissions",
    "ContinuingMissions",
    "Continuing",
    "FirstNotCancelledReason",
)


@_attrs_define
class VoyageCancelResult:
    """
    Attributes:
        voyage (Voyage):
        cancelled_missions (int):
        not_cancelled_missions (int):
        continuing_missions (int):
        continuing (list[ContinuingMission]):
        first_not_cancelled_reason (None | str | Unset):
    """

    voyage: Voyage
    cancelled_missions: int
    not_cancelled_missions: int
    continuing_missions: int
    continuing: list[ContinuingMission]
    first_not_cancelled_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        voyage = self.voyage.to_dict()

        cancelled_missions = self.cancelled_missions

        not_cancelled_missions = self.not_cancelled_missions

        continuing_missions = self.continuing_missions

        continuing = []
        for continuing_item_data in self.continuing:
            continuing_item = continuing_item_data.to_dict()
            continuing.append(continuing_item)

        first_not_cancelled_reason: None | str | Unset
        if isinstance(self.first_not_cancelled_reason, Unset):
            first_not_cancelled_reason = UNSET
        else:
            first_not_cancelled_reason = self.first_not_cancelled_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Voyage": voyage,
                "CancelledMissions": cancelled_missions,
                "NotCancelledMissions": not_cancelled_missions,
                "ContinuingMissions": continuing_missions,
                "Continuing": continuing,
            }
        )
        if first_not_cancelled_reason is not UNSET:
            field_dict["FirstNotCancelledReason"] = first_not_cancelled_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.continuing_mission import ContinuingMission  # noqa: PLC0415
        from ..models.voyage import Voyage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        voyage = Voyage.from_dict(d.pop("Voyage"))

        cancelled_missions = d.pop("CancelledMissions")

        not_cancelled_missions = d.pop("NotCancelledMissions")

        continuing_missions = d.pop("ContinuingMissions")

        continuing = []
        _continuing = d.pop("Continuing")
        for continuing_item_data in _continuing:
            continuing_item = ContinuingMission.from_dict(continuing_item_data)

            continuing.append(continuing_item)

        def _parse_first_not_cancelled_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        first_not_cancelled_reason = _parse_first_not_cancelled_reason(d.pop("FirstNotCancelledReason", UNSET))

        voyage_cancel_result = cls(
            voyage=voyage,
            cancelled_missions=cancelled_missions,
            not_cancelled_missions=not_cancelled_missions,
            continuing_missions=continuing_missions,
            continuing=continuing,
            first_not_cancelled_reason=first_not_cancelled_reason,
        )

        voyage_cancel_result.additional_properties = d
        return voyage_cancel_result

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
