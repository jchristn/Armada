from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_wait_gate_enum import MissionWaitGateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MissionWaitIntervalInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "MissionId",
    "VesselId",
    "VoyageId",
    "CaptainId",
    "Gate",
    "StartedUtc",
    "EndedUtc",
    "Detail",
)


@_attrs_define
class MissionWaitIntervalInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        mission_id (str | Unset):
        vessel_id (None | str | Unset):
        voyage_id (None | str | Unset):
        captain_id (None | str | Unset):
        gate (MissionWaitGateEnum | Unset):
        started_utc (datetime.datetime | Unset):
        ended_utc (datetime.datetime | None | Unset):
        detail (None | str | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    mission_id: str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    gate: MissionWaitGateEnum | Unset = UNSET
    started_utc: datetime.datetime | Unset = UNSET
    ended_utc: datetime.datetime | None | Unset = UNSET
    detail: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        mission_id = self.mission_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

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

        gate: str | Unset = UNSET
        if not isinstance(self.gate, Unset):
            gate = self.gate.value

        started_utc: str | Unset = UNSET
        if not isinstance(self.started_utc, Unset):
            started_utc = utc_text(self.started_utc)

        ended_utc: None | str | Unset
        if isinstance(self.ended_utc, Unset):
            ended_utc = UNSET
        elif isinstance(self.ended_utc, datetime.datetime):
            ended_utc = utc_text(self.ended_utc)
        else:
            ended_utc = self.ended_utc

        detail: None | str | Unset
        if isinstance(self.detail, Unset):
            detail = UNSET
        else:
            detail = self.detail

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if gate is not UNSET:
            field_dict["Gate"] = gate
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if ended_utc is not UNSET:
            field_dict["EndedUtc"] = ended_utc
        if detail is not UNSET:
            field_dict["Detail"] = detail

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        mission_id = d.pop("MissionId", UNSET)

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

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

        _gate = d.pop("Gate", UNSET)
        gate: MissionWaitGateEnum | Unset
        if isinstance(_gate, Unset):
            gate = UNSET
        else:
            gate = MissionWaitGateEnum(_gate)

        _started_utc = d.pop("StartedUtc", UNSET)
        started_utc: datetime.datetime | Unset
        if isinstance(_started_utc, Unset):
            started_utc = UNSET
        else:
            started_utc = datetime.datetime.fromisoformat(_started_utc)

        def _parse_ended_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                ended_utc_type_0 = datetime.datetime.fromisoformat(data)

                return ended_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        ended_utc = _parse_ended_utc(d.pop("EndedUtc", UNSET))

        def _parse_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detail = _parse_detail(d.pop("Detail", UNSET))

        mission_wait_interval_input = cls(
            id=id,
            tenant_id=tenant_id,
            mission_id=mission_id,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            captain_id=captain_id,
            gate=gate,
            started_utc=started_utc,
            ended_utc=ended_utc,
            detail=detail,
        )

        mission_wait_interval_input.additional_properties = d
        return mission_wait_interval_input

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
