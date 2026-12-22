from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.chat_card_option import ChatCardOption


T = TypeVar("T", bound="ChatCard")

_WIRE_NAMES = camel_names(
    "ItemId",
    "Kind",
    "Title",
    "Facts",
    "Options",
    "Detail",
    "Url",
    "Outcome",
    "SeenUtc",
    "AnsweringUtc",
    "ViewerUserId",
    "Basis",
)


@_attrs_define
class ChatCard:
    """
    Attributes:
        item_id (str):
        kind (str):
        title (str):
        facts (list[str]):
        options (list[ChatCardOption]):
        detail (None | str | Unset):
        url (None | str | Unset):
        outcome (None | str | Unset):
        seen_utc (datetime.datetime | None | Unset):
        answering_utc (datetime.datetime | None | Unset):
        viewer_user_id (None | str | Unset):
        basis (None | str | Unset):
    """

    item_id: str
    kind: str
    title: str
    facts: list[str]
    options: list[ChatCardOption]
    detail: None | str | Unset = UNSET
    url: None | str | Unset = UNSET
    outcome: None | str | Unset = UNSET
    seen_utc: datetime.datetime | None | Unset = UNSET
    answering_utc: datetime.datetime | None | Unset = UNSET
    viewer_user_id: None | str | Unset = UNSET
    basis: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        item_id = self.item_id

        kind = self.kind

        title = self.title

        facts = self.facts

        options = []
        for options_item_data in self.options:
            options_item = options_item_data.to_dict()
            options.append(options_item)

        detail: None | str | Unset
        if isinstance(self.detail, Unset):
            detail = UNSET
        else:
            detail = self.detail

        url: None | str | Unset
        if isinstance(self.url, Unset):
            url = UNSET
        else:
            url = self.url

        outcome: None | str | Unset
        if isinstance(self.outcome, Unset):
            outcome = UNSET
        else:
            outcome = self.outcome

        seen_utc: None | str | Unset
        if isinstance(self.seen_utc, Unset):
            seen_utc = UNSET
        elif isinstance(self.seen_utc, datetime.datetime):
            seen_utc = utc_text(self.seen_utc)
        else:
            seen_utc = self.seen_utc

        answering_utc: None | str | Unset
        if isinstance(self.answering_utc, Unset):
            answering_utc = UNSET
        elif isinstance(self.answering_utc, datetime.datetime):
            answering_utc = utc_text(self.answering_utc)
        else:
            answering_utc = self.answering_utc

        viewer_user_id: None | str | Unset
        if isinstance(self.viewer_user_id, Unset):
            viewer_user_id = UNSET
        else:
            viewer_user_id = self.viewer_user_id

        basis: None | str | Unset
        if isinstance(self.basis, Unset):
            basis = UNSET
        else:
            basis = self.basis

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ItemId": item_id,
                "Kind": kind,
                "Title": title,
                "Facts": facts,
                "Options": options,
            }
        )
        if detail is not UNSET:
            field_dict["Detail"] = detail
        if url is not UNSET:
            field_dict["Url"] = url
        if outcome is not UNSET:
            field_dict["Outcome"] = outcome
        if seen_utc is not UNSET:
            field_dict["SeenUtc"] = seen_utc
        if answering_utc is not UNSET:
            field_dict["AnsweringUtc"] = answering_utc
        if viewer_user_id is not UNSET:
            field_dict["ViewerUserId"] = viewer_user_id
        if basis is not UNSET:
            field_dict["Basis"] = basis

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.chat_card_option import ChatCardOption  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        item_id = d.pop("ItemId")

        kind = d.pop("Kind")

        title = d.pop("Title")

        facts = cast(list[str], d.pop("Facts"))

        options = []
        _options = d.pop("Options")
        for options_item_data in _options:
            options_item = ChatCardOption.from_dict(options_item_data)

            options.append(options_item)

        def _parse_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detail = _parse_detail(d.pop("Detail", UNSET))

        def _parse_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        url = _parse_url(d.pop("Url", UNSET))

        def _parse_outcome(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        outcome = _parse_outcome(d.pop("Outcome", UNSET))

        def _parse_seen_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                seen_utc_type_0 = datetime.datetime.fromisoformat(data)

                return seen_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        seen_utc = _parse_seen_utc(d.pop("SeenUtc", UNSET))

        def _parse_answering_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                answering_utc_type_0 = datetime.datetime.fromisoformat(data)

                return answering_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        answering_utc = _parse_answering_utc(d.pop("AnsweringUtc", UNSET))

        def _parse_viewer_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        viewer_user_id = _parse_viewer_user_id(d.pop("ViewerUserId", UNSET))

        def _parse_basis(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        basis = _parse_basis(d.pop("Basis", UNSET))

        chat_card = cls(
            item_id=item_id,
            kind=kind,
            title=title,
            facts=facts,
            options=options,
            detail=detail,
            url=url,
            outcome=outcome,
            seen_utc=seen_utc,
            answering_utc=answering_utc,
            viewer_user_id=viewer_user_id,
            basis=basis,
        )

        chat_card.additional_properties = d
        return chat_card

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
