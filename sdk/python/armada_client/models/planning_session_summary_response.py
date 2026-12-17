from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.planning_draft_mission import PlanningDraftMission


T = TypeVar("T", bound="PlanningSessionSummaryResponse")

_WIRE_NAMES = camel_names(
    "SessionId",
    "MessageId",
    "Title",
    "Description",
    "Method",
    "Missions",
)


@_attrs_define
class PlanningSessionSummaryResponse:
    """
    Attributes:
        session_id (str):
        message_id (str):
        title (str):
        description (str):
        method (str):
        missions (list[PlanningDraftMission]):
    """

    session_id: str
    message_id: str
    title: str
    description: str
    method: str
    missions: list[PlanningDraftMission]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        session_id = self.session_id

        message_id = self.message_id

        title = self.title

        description = self.description

        method = self.method

        missions = []
        for missions_item_data in self.missions:
            missions_item = missions_item_data.to_dict()
            missions.append(missions_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SessionId": session_id,
                "MessageId": message_id,
                "Title": title,
                "Description": description,
                "Method": method,
                "Missions": missions,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.planning_draft_mission import PlanningDraftMission  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        session_id = d.pop("SessionId")

        message_id = d.pop("MessageId")

        title = d.pop("Title")

        description = d.pop("Description")

        method = d.pop("Method")

        missions = []
        _missions = d.pop("Missions")
        for missions_item_data in _missions:
            missions_item = PlanningDraftMission.from_dict(missions_item_data)

            missions.append(missions_item)

        planning_session_summary_response = cls(
            session_id=session_id,
            message_id=message_id,
            title=title,
            description=description,
            method=method,
            missions=missions,
        )

        planning_session_summary_response.additional_properties = d
        return planning_session_summary_response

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
