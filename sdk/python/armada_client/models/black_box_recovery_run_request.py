from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_note_author_kind_enum import BlackBoxNoteAuthorKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxRecoveryRunRequest")

_WIRE_NAMES = camel_names(
    "DryRun",
    "ConfirmToken",
    "AcknowledgeDataLoss",
    "AuthorKind",
)


@_attrs_define
class BlackBoxRecoveryRunRequest:
    """
    Attributes:
        dry_run (bool | Unset):
        confirm_token (None | str | Unset):
        acknowledge_data_loss (bool | Unset):
        author_kind (BlackBoxNoteAuthorKindEnum | None | Unset):
    """

    dry_run: bool | Unset = UNSET
    confirm_token: None | str | Unset = UNSET
    acknowledge_data_loss: bool | Unset = UNSET
    author_kind: BlackBoxNoteAuthorKindEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        dry_run = self.dry_run

        confirm_token: None | str | Unset
        if isinstance(self.confirm_token, Unset):
            confirm_token = UNSET
        else:
            confirm_token = self.confirm_token

        acknowledge_data_loss = self.acknowledge_data_loss

        author_kind: None | str | Unset
        if isinstance(self.author_kind, Unset):
            author_kind = UNSET
        elif isinstance(self.author_kind, BlackBoxNoteAuthorKindEnum):
            author_kind = self.author_kind.value
        else:
            author_kind = self.author_kind

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if dry_run is not UNSET:
            field_dict["DryRun"] = dry_run
        if confirm_token is not UNSET:
            field_dict["ConfirmToken"] = confirm_token
        if acknowledge_data_loss is not UNSET:
            field_dict["AcknowledgeDataLoss"] = acknowledge_data_loss
        if author_kind is not UNSET:
            field_dict["AuthorKind"] = author_kind

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        dry_run = d.pop("DryRun", UNSET)

        def _parse_confirm_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        confirm_token = _parse_confirm_token(d.pop("ConfirmToken", UNSET))

        acknowledge_data_loss = d.pop("AcknowledgeDataLoss", UNSET)

        def _parse_author_kind(data: object) -> BlackBoxNoteAuthorKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                author_kind_type_0 = BlackBoxNoteAuthorKindEnum(data)

                return author_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxNoteAuthorKindEnum | None | Unset, data)

        author_kind = _parse_author_kind(d.pop("AuthorKind", UNSET))

        black_box_recovery_run_request = cls(
            dry_run=dry_run,
            confirm_token=confirm_token,
            acknowledge_data_loss=acknowledge_data_loss,
            author_kind=author_kind,
        )

        black_box_recovery_run_request.additional_properties = d
        return black_box_recovery_run_request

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
