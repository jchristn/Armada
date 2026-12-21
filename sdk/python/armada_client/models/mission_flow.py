from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.mission_flow_link import MissionFlowLink
    from ..models.mission_flow_request import MissionFlowRequest
    from ..models.mission_flow_stage import MissionFlowStage


T = TypeVar("T", bound="MissionFlow")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Title",
    "Request",
    "Stages",
    "Truncated",
    "Links",
    "LinkCount",
    "GeneratedUtc",
    "VoyageId",
    "VoyageTitle",
    "VesselId",
)


@_attrs_define
class MissionFlow:
    """
    Attributes:
        mission_id (str):
        title (str):
        request (MissionFlowRequest):
        stages (list[MissionFlowStage]):
        truncated (bool):
        links (list[MissionFlowLink]):
        link_count (int):
        generated_utc (datetime.datetime):
        voyage_id (None | str | Unset):
        voyage_title (None | str | Unset):
        vessel_id (None | str | Unset):
    """

    mission_id: str
    title: str
    request: MissionFlowRequest
    stages: list[MissionFlowStage]
    truncated: bool
    links: list[MissionFlowLink]
    link_count: int
    generated_utc: datetime.datetime
    voyage_id: None | str | Unset = UNSET
    voyage_title: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_id = self.mission_id

        title = self.title

        request = self.request.to_dict()

        stages = []
        for stages_item_data in self.stages:
            stages_item = stages_item_data.to_dict()
            stages.append(stages_item)

        truncated = self.truncated

        links = []
        for links_item_data in self.links:
            links_item = links_item_data.to_dict()
            links.append(links_item)

        link_count = self.link_count

        generated_utc = utc_text(self.generated_utc)

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        voyage_title: None | str | Unset
        if isinstance(self.voyage_title, Unset):
            voyage_title = UNSET
        else:
            voyage_title = self.voyage_title

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Title": title,
                "Request": request,
                "Stages": stages,
                "Truncated": truncated,
                "Links": links,
                "LinkCount": link_count,
                "GeneratedUtc": generated_utc,
            }
        )
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if voyage_title is not UNSET:
            field_dict["VoyageTitle"] = voyage_title
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mission_flow_link import MissionFlowLink  # noqa: PLC0415
        from ..models.mission_flow_request import MissionFlowRequest  # noqa: PLC0415
        from ..models.mission_flow_stage import MissionFlowStage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        title = d.pop("Title")

        request = MissionFlowRequest.from_dict(d.pop("Request"))

        stages = []
        _stages = d.pop("Stages")
        for stages_item_data in _stages:
            stages_item = MissionFlowStage.from_dict(stages_item_data)

            stages.append(stages_item)

        truncated = d.pop("Truncated")

        links = []
        _links = d.pop("Links")
        for links_item_data in _links:
            links_item = MissionFlowLink.from_dict(links_item_data)

            links.append(links_item)

        link_count = d.pop("LinkCount")

        generated_utc = datetime.datetime.fromisoformat(d.pop("GeneratedUtc"))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_voyage_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_title = _parse_voyage_title(d.pop("VoyageTitle", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        mission_flow = cls(
            mission_id=mission_id,
            title=title,
            request=request,
            stages=stages,
            truncated=truncated,
            links=links,
            link_count=link_count,
            generated_utc=generated_utc,
            voyage_id=voyage_id,
            voyage_title=voyage_title,
            vessel_id=vessel_id,
        )

        mission_flow.additional_properties = d
        return mission_flow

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
