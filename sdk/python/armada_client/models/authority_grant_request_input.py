from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.authority_scope_input import AuthorityScopeInput


T = TypeVar("T", bound="AuthorityGrantRequestInput")

_WIRE_NAMES = camel_names(
    "Kind",
    "Scopes",
    "Delegable",
    "ParallelLimit",
    "HeadcountLimit",
    "DepthLimit",
    "RetuneLimit",
    "RetunePeriodHours",
    "TrialRequired",
    "AfterUntrusted",
    "RatePerHour",
    "ExpiresUtc",
    "Reason",
)


@_attrs_define
class AuthorityGrantRequestInput:
    """
    Attributes:
        kind (AuthorityKindEnum | None | Unset):
        scopes (list[AuthorityScopeInput] | Unset):
        delegable (bool | Unset):
        parallel_limit (int | None | Unset):
        headcount_limit (int | None | Unset):
        depth_limit (int | None | Unset):
        retune_limit (int | None | Unset):
        retune_period_hours (int | None | Unset):
        trial_required (bool | Unset):
        after_untrusted (bool | Unset):
        rate_per_hour (int | None | Unset):
        expires_utc (datetime.datetime | None | Unset):
        reason (None | str | Unset):
    """

    kind: AuthorityKindEnum | None | Unset = UNSET
    scopes: list[AuthorityScopeInput] | Unset = UNSET
    delegable: bool | Unset = UNSET
    parallel_limit: int | None | Unset = UNSET
    headcount_limit: int | None | Unset = UNSET
    depth_limit: int | None | Unset = UNSET
    retune_limit: int | None | Unset = UNSET
    retune_period_hours: int | None | Unset = UNSET
    trial_required: bool | Unset = UNSET
    after_untrusted: bool | Unset = UNSET
    rate_per_hour: int | None | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, AuthorityKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        scopes: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.scopes, Unset):
            scopes = []
            for scopes_item_data in self.scopes:
                scopes_item = scopes_item_data.to_dict()
                scopes.append(scopes_item)

        delegable = self.delegable

        parallel_limit: int | None | Unset
        if isinstance(self.parallel_limit, Unset):
            parallel_limit = UNSET
        else:
            parallel_limit = self.parallel_limit

        headcount_limit: int | None | Unset
        if isinstance(self.headcount_limit, Unset):
            headcount_limit = UNSET
        else:
            headcount_limit = self.headcount_limit

        depth_limit: int | None | Unset
        if isinstance(self.depth_limit, Unset):
            depth_limit = UNSET
        else:
            depth_limit = self.depth_limit

        retune_limit: int | None | Unset
        if isinstance(self.retune_limit, Unset):
            retune_limit = UNSET
        else:
            retune_limit = self.retune_limit

        retune_period_hours: int | None | Unset
        if isinstance(self.retune_period_hours, Unset):
            retune_period_hours = UNSET
        else:
            retune_period_hours = self.retune_period_hours

        trial_required = self.trial_required

        after_untrusted = self.after_untrusted

        rate_per_hour: int | None | Unset
        if isinstance(self.rate_per_hour, Unset):
            rate_per_hour = UNSET
        else:
            rate_per_hour = self.rate_per_hour

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if scopes is not UNSET:
            field_dict["Scopes"] = scopes
        if delegable is not UNSET:
            field_dict["Delegable"] = delegable
        if parallel_limit is not UNSET:
            field_dict["ParallelLimit"] = parallel_limit
        if headcount_limit is not UNSET:
            field_dict["HeadcountLimit"] = headcount_limit
        if depth_limit is not UNSET:
            field_dict["DepthLimit"] = depth_limit
        if retune_limit is not UNSET:
            field_dict["RetuneLimit"] = retune_limit
        if retune_period_hours is not UNSET:
            field_dict["RetunePeriodHours"] = retune_period_hours
        if trial_required is not UNSET:
            field_dict["TrialRequired"] = trial_required
        if after_untrusted is not UNSET:
            field_dict["AfterUntrusted"] = after_untrusted
        if rate_per_hour is not UNSET:
            field_dict["RatePerHour"] = rate_per_hour
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_scope_input import AuthorityScopeInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_kind(data: object) -> AuthorityKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = AuthorityKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AuthorityKindEnum | None | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        _scopes = d.pop("Scopes", UNSET)
        scopes: list[AuthorityScopeInput] | Unset = UNSET
        if _scopes is not UNSET:
            scopes = []
            for scopes_item_data in _scopes:
                scopes_item = AuthorityScopeInput.from_dict(scopes_item_data)

                scopes.append(scopes_item)

        delegable = d.pop("Delegable", UNSET)

        def _parse_parallel_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        parallel_limit = _parse_parallel_limit(d.pop("ParallelLimit", UNSET))

        def _parse_headcount_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        headcount_limit = _parse_headcount_limit(d.pop("HeadcountLimit", UNSET))

        def _parse_depth_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        depth_limit = _parse_depth_limit(d.pop("DepthLimit", UNSET))

        def _parse_retune_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        retune_limit = _parse_retune_limit(d.pop("RetuneLimit", UNSET))

        def _parse_retune_period_hours(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        retune_period_hours = _parse_retune_period_hours(d.pop("RetunePeriodHours", UNSET))

        trial_required = d.pop("TrialRequired", UNSET)

        after_untrusted = d.pop("AfterUntrusted", UNSET)

        def _parse_rate_per_hour(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        rate_per_hour = _parse_rate_per_hour(d.pop("RatePerHour", UNSET))

        def _parse_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        expires_utc = _parse_expires_utc(d.pop("ExpiresUtc", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        authority_grant_request_input = cls(
            kind=kind,
            scopes=scopes,
            delegable=delegable,
            parallel_limit=parallel_limit,
            headcount_limit=headcount_limit,
            depth_limit=depth_limit,
            retune_limit=retune_limit,
            retune_period_hours=retune_period_hours,
            trial_required=trial_required,
            after_untrusted=after_untrusted,
            rate_per_hour=rate_per_hour,
            expires_utc=expires_utc,
            reason=reason,
        )

        authority_grant_request_input.additional_properties = d
        return authority_grant_request_input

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
