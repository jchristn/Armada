from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ObjectiveRefinementApplyRequest")

_WIRE_NAMES = camel_names(
    "MessageId",
    "MarkMessageSelected",
    "PromoteBacklogState",
    "EndSession",
)


@_attrs_define
class ObjectiveRefinementApplyRequest:
    """
    Attributes:
        message_id (None | str | Unset):
        mark_message_selected (bool | Unset):
        promote_backlog_state (bool | Unset):
        end_session (bool | Unset):
    """

    message_id: None | str | Unset = UNSET
    mark_message_selected: bool | Unset = UNSET
    promote_backlog_state: bool | Unset = UNSET
    end_session: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        message_id: None | str | Unset
        if isinstance(self.message_id, Unset):
            message_id = UNSET
        else:
            message_id = self.message_id

        mark_message_selected = self.mark_message_selected

        promote_backlog_state = self.promote_backlog_state

        end_session = self.end_session

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if message_id is not UNSET:
            field_dict["MessageId"] = message_id
        if mark_message_selected is not UNSET:
            field_dict["MarkMessageSelected"] = mark_message_selected
        if promote_backlog_state is not UNSET:
            field_dict["PromoteBacklogState"] = promote_backlog_state
        if end_session is not UNSET:
            field_dict["EndSession"] = end_session

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_id = _parse_message_id(d.pop("MessageId", UNSET))

        mark_message_selected = d.pop("MarkMessageSelected", UNSET)

        promote_backlog_state = d.pop("PromoteBacklogState", UNSET)

        end_session = d.pop("EndSession", UNSET)

        objective_refinement_apply_request = cls(
            message_id=message_id,
            mark_message_selected=mark_message_selected,
            promote_backlog_state=promote_backlog_state,
            end_session=end_session,
        )

        objective_refinement_apply_request.additional_properties = d
        return objective_refinement_apply_request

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
