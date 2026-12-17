from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_status_count import BlackBoxStatusCount


T = TypeVar("T", bound="BlackBoxVoyageRollup")

_WIRE_NAMES = camel_names(
    "MissionTotal",
    "MissionsByStatus",
    "FailedMissionIds",
    "FailedMissionEntryIds",
    "CascadeRootMissionId",
    "CascadeRootEntryId",
    "SettlementRule",
    "HaltReason",
)


@_attrs_define
class BlackBoxVoyageRollup:
    """
    Attributes:
        mission_total (int):
        missions_by_status (list[BlackBoxStatusCount]):
        failed_mission_ids (list[str]):
        failed_mission_entry_ids (list[str]):
        cascade_root_mission_id (None | str | Unset):
        cascade_root_entry_id (None | str | Unset):
        settlement_rule (None | str | Unset):
        halt_reason (None | str | Unset):
    """

    mission_total: int
    missions_by_status: list[BlackBoxStatusCount]
    failed_mission_ids: list[str]
    failed_mission_entry_ids: list[str]
    cascade_root_mission_id: None | str | Unset = UNSET
    cascade_root_entry_id: None | str | Unset = UNSET
    settlement_rule: None | str | Unset = UNSET
    halt_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_total = self.mission_total

        missions_by_status = []
        for missions_by_status_item_data in self.missions_by_status:
            missions_by_status_item = missions_by_status_item_data.to_dict()
            missions_by_status.append(missions_by_status_item)

        failed_mission_ids = self.failed_mission_ids

        failed_mission_entry_ids = self.failed_mission_entry_ids

        cascade_root_mission_id: None | str | Unset
        if isinstance(self.cascade_root_mission_id, Unset):
            cascade_root_mission_id = UNSET
        else:
            cascade_root_mission_id = self.cascade_root_mission_id

        cascade_root_entry_id: None | str | Unset
        if isinstance(self.cascade_root_entry_id, Unset):
            cascade_root_entry_id = UNSET
        else:
            cascade_root_entry_id = self.cascade_root_entry_id

        settlement_rule: None | str | Unset
        if isinstance(self.settlement_rule, Unset):
            settlement_rule = UNSET
        else:
            settlement_rule = self.settlement_rule

        halt_reason: None | str | Unset
        if isinstance(self.halt_reason, Unset):
            halt_reason = UNSET
        else:
            halt_reason = self.halt_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionTotal": mission_total,
                "MissionsByStatus": missions_by_status,
                "FailedMissionIds": failed_mission_ids,
                "FailedMissionEntryIds": failed_mission_entry_ids,
            }
        )
        if cascade_root_mission_id is not UNSET:
            field_dict["CascadeRootMissionId"] = cascade_root_mission_id
        if cascade_root_entry_id is not UNSET:
            field_dict["CascadeRootEntryId"] = cascade_root_entry_id
        if settlement_rule is not UNSET:
            field_dict["SettlementRule"] = settlement_rule
        if halt_reason is not UNSET:
            field_dict["HaltReason"] = halt_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_status_count import BlackBoxStatusCount  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_total = d.pop("MissionTotal")

        missions_by_status = []
        _missions_by_status = d.pop("MissionsByStatus")
        for missions_by_status_item_data in _missions_by_status:
            missions_by_status_item = BlackBoxStatusCount.from_dict(missions_by_status_item_data)

            missions_by_status.append(missions_by_status_item)

        failed_mission_ids = cast(list[str], d.pop("FailedMissionIds"))

        failed_mission_entry_ids = cast(list[str], d.pop("FailedMissionEntryIds"))

        def _parse_cascade_root_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cascade_root_mission_id = _parse_cascade_root_mission_id(d.pop("CascadeRootMissionId", UNSET))

        def _parse_cascade_root_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cascade_root_entry_id = _parse_cascade_root_entry_id(d.pop("CascadeRootEntryId", UNSET))

        def _parse_settlement_rule(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        settlement_rule = _parse_settlement_rule(d.pop("SettlementRule", UNSET))

        def _parse_halt_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        halt_reason = _parse_halt_reason(d.pop("HaltReason", UNSET))

        black_box_voyage_rollup = cls(
            mission_total=mission_total,
            missions_by_status=missions_by_status,
            failed_mission_ids=failed_mission_ids,
            failed_mission_entry_ids=failed_mission_entry_ids,
            cascade_root_mission_id=cascade_root_mission_id,
            cascade_root_entry_id=cascade_root_entry_id,
            settlement_rule=settlement_rule,
            halt_reason=halt_reason,
        )

        black_box_voyage_rollup.additional_properties = d
        return black_box_voyage_rollup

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
