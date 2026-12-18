from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.proposal import Proposal


T = TypeVar("T", bound="InboxAnswer")

_WIRE_NAMES = camel_names(
    "ItemId",
    "Kind",
    "Option",
    "Message",
    "Proposal",
)


@_attrs_define
class InboxAnswer:
    """
    Attributes:
        item_id (str):
        kind (str):
        option (str):
        message (None | str | Unset):
        proposal (None | Proposal | Unset):
    """

    item_id: str
    kind: str
    option: str
    message: None | str | Unset = UNSET
    proposal: None | Proposal | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.proposal import Proposal  # noqa: PLC0415

        item_id = self.item_id

        kind = self.kind

        option = self.option

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        proposal: dict[str, Any] | None | Unset
        if isinstance(self.proposal, Unset):
            proposal = UNSET
        elif isinstance(self.proposal, Proposal):
            proposal = self.proposal.to_dict()
        else:
            proposal = self.proposal

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ItemId": item_id,
                "Kind": kind,
                "Option": option,
            }
        )
        if message is not UNSET:
            field_dict["Message"] = message
        if proposal is not UNSET:
            field_dict["Proposal"] = proposal

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.proposal import Proposal  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        item_id = d.pop("ItemId")

        kind = d.pop("Kind")

        option = d.pop("Option")

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_proposal(data: object) -> None | Proposal | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                proposal_type_0 = Proposal.from_dict(data)

                return proposal_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Proposal | Unset, data)

        proposal = _parse_proposal(d.pop("Proposal", UNSET))

        inbox_answer = cls(
            item_id=item_id,
            kind=kind,
            option=option,
            message=message,
            proposal=proposal,
        )

        inbox_answer.additional_properties = d
        return inbox_answer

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
