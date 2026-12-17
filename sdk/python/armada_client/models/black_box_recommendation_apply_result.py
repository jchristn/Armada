from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.black_box_action import BlackBoxAction


T = TypeVar("T", bound="BlackBoxRecommendationApplyResult")

_WIRE_NAMES = camel_names(
    "EntryId",
    "RecommendationId",
    "DryRun",
    "Succeeded",
    "ConfirmToken",
    "ConfirmTokenExpiresUtc",
    "Action",
    "Message",
)


@_attrs_define
class BlackBoxRecommendationApplyResult:
    """
    Attributes:
        entry_id (str):
        recommendation_id (str):
        dry_run (bool):
        succeeded (bool):
        confirm_token (None | str | Unset):
        confirm_token_expires_utc (datetime.datetime | None | Unset):
        action (BlackBoxAction | None | Unset):
        message (None | str | Unset):
    """

    entry_id: str
    recommendation_id: str
    dry_run: bool
    succeeded: bool
    confirm_token: None | str | Unset = UNSET
    confirm_token_expires_utc: datetime.datetime | None | Unset = UNSET
    action: BlackBoxAction | None | Unset = UNSET
    message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_action import BlackBoxAction  # noqa: PLC0415

        entry_id = self.entry_id

        recommendation_id = self.recommendation_id

        dry_run = self.dry_run

        succeeded = self.succeeded

        confirm_token: None | str | Unset
        if isinstance(self.confirm_token, Unset):
            confirm_token = UNSET
        else:
            confirm_token = self.confirm_token

        confirm_token_expires_utc: None | str | Unset
        if isinstance(self.confirm_token_expires_utc, Unset):
            confirm_token_expires_utc = UNSET
        elif isinstance(self.confirm_token_expires_utc, datetime.datetime):
            confirm_token_expires_utc = utc_text(self.confirm_token_expires_utc)
        else:
            confirm_token_expires_utc = self.confirm_token_expires_utc

        action: dict[str, Any] | None | Unset
        if isinstance(self.action, Unset):
            action = UNSET
        elif isinstance(self.action, BlackBoxAction):
            action = self.action.to_dict()
        else:
            action = self.action

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EntryId": entry_id,
                "RecommendationId": recommendation_id,
                "DryRun": dry_run,
                "Succeeded": succeeded,
            }
        )
        if confirm_token is not UNSET:
            field_dict["ConfirmToken"] = confirm_token
        if confirm_token_expires_utc is not UNSET:
            field_dict["ConfirmTokenExpiresUtc"] = confirm_token_expires_utc
        if action is not UNSET:
            field_dict["Action"] = action
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_action import BlackBoxAction  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        entry_id = d.pop("EntryId")

        recommendation_id = d.pop("RecommendationId")

        dry_run = d.pop("DryRun")

        succeeded = d.pop("Succeeded")

        def _parse_confirm_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        confirm_token = _parse_confirm_token(d.pop("ConfirmToken", UNSET))

        def _parse_confirm_token_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                confirm_token_expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return confirm_token_expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        confirm_token_expires_utc = _parse_confirm_token_expires_utc(d.pop("ConfirmTokenExpiresUtc", UNSET))

        def _parse_action(data: object) -> BlackBoxAction | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                action_type_0 = BlackBoxAction.from_dict(data)

                return action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxAction | None | Unset, data)

        action = _parse_action(d.pop("Action", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        black_box_recommendation_apply_result = cls(
            entry_id=entry_id,
            recommendation_id=recommendation_id,
            dry_run=dry_run,
            succeeded=succeeded,
            confirm_token=confirm_token,
            confirm_token_expires_utc=confirm_token_expires_utc,
            action=action,
            message=message,
        )

        black_box_recommendation_apply_result.additional_properties = d
        return black_box_recommendation_apply_result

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
