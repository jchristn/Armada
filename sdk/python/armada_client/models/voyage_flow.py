from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.voyage_status_enum import VoyageStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.mission_flow_request import MissionFlowRequest
    from ..models.voyage_flow_mission import VoyageFlowMission


T = TypeVar("T", bound="VoyageFlow")

_WIRE_NAMES = camel_names(
    "VoyageId",
    "Title",
    "Status",
    "CreatedUtc",
    "Request",
    "Missions",
    "MissionCount",
    "Truncated",
    "GeneratedUtc",
    "VesselId",
    "CompletedUtc",
)


@_attrs_define
class VoyageFlow:
    """
    Attributes:
        voyage_id (str):
        title (str):
        status (VoyageStatusEnum):
        created_utc (datetime.datetime):
        request (MissionFlowRequest):
        missions (list[VoyageFlowMission]):
        mission_count (int):
        truncated (bool):
        generated_utc (datetime.datetime):
        vessel_id (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    voyage_id: str
    title: str
    status: VoyageStatusEnum
    created_utc: datetime.datetime
    request: MissionFlowRequest
    missions: list[VoyageFlowMission]
    mission_count: int
    truncated: bool
    generated_utc: datetime.datetime
    vessel_id: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        voyage_id = self.voyage_id

        title = self.title

        status = self.status.value

        created_utc = utc_text(self.created_utc)

        request = self.request.to_dict()

        missions = []
        for missions_item_data in self.missions:
            missions_item = missions_item_data.to_dict()
            missions.append(missions_item)

        mission_count = self.mission_count

        truncated = self.truncated

        generated_utc = utc_text(self.generated_utc)

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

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
                "VoyageId": voyage_id,
                "Title": title,
                "Status": status,
                "CreatedUtc": created_utc,
                "Request": request,
                "Missions": missions,
                "MissionCount": mission_count,
                "Truncated": truncated,
                "GeneratedUtc": generated_utc,
            }
        )
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mission_flow_request import MissionFlowRequest  # noqa: PLC0415
        from ..models.voyage_flow_mission import VoyageFlowMission  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        voyage_id = d.pop("VoyageId")

        title = d.pop("Title")

        status = VoyageStatusEnum(d.pop("Status"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        request = MissionFlowRequest.from_dict(d.pop("Request"))

        missions = []
        _missions = d.pop("Missions")
        for missions_item_data in _missions:
            missions_item = VoyageFlowMission.from_dict(missions_item_data)

            missions.append(missions_item)

        mission_count = d.pop("MissionCount")

        truncated = d.pop("Truncated")

        generated_utc = datetime.datetime.fromisoformat(d.pop("GeneratedUtc"))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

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

        voyage_flow = cls(
            voyage_id=voyage_id,
            title=title,
            status=status,
            created_utc=created_utc,
            request=request,
            missions=missions,
            mission_count=mission_count,
            truncated=truncated,
            generated_utc=generated_utc,
            vessel_id=vessel_id,
            completed_utc=completed_utc,
        )

        voyage_flow.additional_properties = d
        return voyage_flow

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
