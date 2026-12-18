from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.retune_trial_kind_enum import RetuneTrialKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RetuneTrialOptions")

_WIRE_NAMES = camel_names(
    "Kind",
    "SharePercent",
    "WindowMissions",
    "MaxHours",
    "ReplayCount",
    "MissionIds",
    "PackId",
)


@_attrs_define
class RetuneTrialOptions:
    """
    Attributes:
        kind (RetuneTrialKindEnum | Unset):
        share_percent (int | None | Unset):
        window_missions (int | None | Unset):
        max_hours (int | None | Unset):
        replay_count (int | None | Unset):
        mission_ids (list[str] | None | Unset):
        pack_id (None | str | Unset):
    """

    kind: RetuneTrialKindEnum | Unset = UNSET
    share_percent: int | None | Unset = UNSET
    window_missions: int | None | Unset = UNSET
    max_hours: int | None | Unset = UNSET
    replay_count: int | None | Unset = UNSET
    mission_ids: list[str] | None | Unset = UNSET
    pack_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind: str | Unset = UNSET
        if not isinstance(self.kind, Unset):
            kind = self.kind.value

        share_percent: int | None | Unset
        if isinstance(self.share_percent, Unset):
            share_percent = UNSET
        else:
            share_percent = self.share_percent

        window_missions: int | None | Unset
        if isinstance(self.window_missions, Unset):
            window_missions = UNSET
        else:
            window_missions = self.window_missions

        max_hours: int | None | Unset
        if isinstance(self.max_hours, Unset):
            max_hours = UNSET
        else:
            max_hours = self.max_hours

        replay_count: int | None | Unset
        if isinstance(self.replay_count, Unset):
            replay_count = UNSET
        else:
            replay_count = self.replay_count

        mission_ids: list[str] | None | Unset
        if isinstance(self.mission_ids, Unset):
            mission_ids = UNSET
        elif isinstance(self.mission_ids, list):
            mission_ids = self.mission_ids

        else:
            mission_ids = self.mission_ids

        pack_id: None | str | Unset
        if isinstance(self.pack_id, Unset):
            pack_id = UNSET
        else:
            pack_id = self.pack_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if share_percent is not UNSET:
            field_dict["SharePercent"] = share_percent
        if window_missions is not UNSET:
            field_dict["WindowMissions"] = window_missions
        if max_hours is not UNSET:
            field_dict["MaxHours"] = max_hours
        if replay_count is not UNSET:
            field_dict["ReplayCount"] = replay_count
        if mission_ids is not UNSET:
            field_dict["MissionIds"] = mission_ids
        if pack_id is not UNSET:
            field_dict["PackId"] = pack_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _kind = d.pop("Kind", UNSET)
        kind: RetuneTrialKindEnum | Unset
        if isinstance(_kind, Unset):
            kind = UNSET
        else:
            kind = RetuneTrialKindEnum(_kind)

        def _parse_share_percent(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        share_percent = _parse_share_percent(d.pop("SharePercent", UNSET))

        def _parse_window_missions(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        window_missions = _parse_window_missions(d.pop("WindowMissions", UNSET))

        def _parse_max_hours(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_hours = _parse_max_hours(d.pop("MaxHours", UNSET))

        def _parse_replay_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        replay_count = _parse_replay_count(d.pop("ReplayCount", UNSET))

        def _parse_mission_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                mission_ids_type_0 = cast(list[str], data)

                return mission_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        mission_ids = _parse_mission_ids(d.pop("MissionIds", UNSET))

        def _parse_pack_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pack_id = _parse_pack_id(d.pop("PackId", UNSET))

        retune_trial_options = cls(
            kind=kind,
            share_percent=share_percent,
            window_missions=window_missions,
            max_hours=max_hours,
            replay_count=replay_count,
            mission_ids=mission_ids,
            pack_id=pack_id,
        )

        retune_trial_options.additional_properties = d
        return retune_trial_options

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
