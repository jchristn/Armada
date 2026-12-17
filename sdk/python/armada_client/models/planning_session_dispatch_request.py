from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_target_input import CaptainTargetInput
    from ..models.planning_draft_mission_input import PlanningDraftMissionInput


T = TypeVar("T", bound="PlanningSessionDispatchRequest")

_WIRE_NAMES = camel_names(
    "MessageId",
    "Title",
    "Description",
    "CaptainTarget",
    "Missions",
)


@_attrs_define
class PlanningSessionDispatchRequest:
    """
    Attributes:
        message_id (None | str | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        captain_target (CaptainTargetInput | None | Unset):
        missions (list[PlanningDraftMissionInput] | Unset):
    """

    message_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    captain_target: CaptainTargetInput | None | Unset = UNSET
    missions: list[PlanningDraftMissionInput] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415

        message_id: None | str | Unset
        if isinstance(self.message_id, Unset):
            message_id = UNSET
        else:
            message_id = self.message_id

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        captain_target: dict[str, Any] | None | Unset
        if isinstance(self.captain_target, Unset):
            captain_target = UNSET
        elif isinstance(self.captain_target, CaptainTargetInput):
            captain_target = self.captain_target.to_dict()
        else:
            captain_target = self.captain_target

        missions: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.missions, Unset):
            missions = []
            for missions_item_data in self.missions:
                missions_item = missions_item_data.to_dict()
                missions.append(missions_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if message_id is not UNSET:
            field_dict["MessageId"] = message_id
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if captain_target is not UNSET:
            field_dict["CaptainTarget"] = captain_target
        if missions is not UNSET:
            field_dict["Missions"] = missions

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415
        from ..models.planning_draft_mission_input import PlanningDraftMissionInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_id = _parse_message_id(d.pop("MessageId", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_captain_target(data: object) -> CaptainTargetInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                captain_target_type_0 = CaptainTargetInput.from_dict(data)

                return captain_target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTargetInput | None | Unset, data)

        captain_target = _parse_captain_target(d.pop("CaptainTarget", UNSET))

        _missions = d.pop("Missions", UNSET)
        missions: list[PlanningDraftMissionInput] | Unset = UNSET
        if _missions is not UNSET:
            missions = []
            for missions_item_data in _missions:
                missions_item = PlanningDraftMissionInput.from_dict(missions_item_data)

                missions.append(missions_item)

        planning_session_dispatch_request = cls(
            message_id=message_id,
            title=title,
            description=description,
            captain_target=captain_target,
            missions=missions,
        )

        planning_session_dispatch_request.additional_properties = d
        return planning_session_dispatch_request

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
