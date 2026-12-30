from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.already_answered_detail import AlreadyAnsweredDetail
    from ..models.conversation_question_set import ConversationQuestionSet
    from ..models.dispute import Dispute
    from ..models.escalation import Escalation
    from ..models.inbox_option import InboxOption
    from ..models.proposal import Proposal


T = TypeVar("T", bound="InboxItemDetail")

_WIRE_NAMES = camel_names(
    "Id",
    "Kind",
    "Options",
    "Proposal",
    "Escalation",
    "QuestionSet",
    "Dispute",
    "Answered",
    "WaitingPeerName",
)


@_attrs_define
class InboxItemDetail:
    """
    Attributes:
        id (str):
        kind (str):
        options (list[InboxOption]):
        proposal (None | Proposal | Unset):
        escalation (Escalation | None | Unset):
        question_set (ConversationQuestionSet | None | Unset):
        dispute (Dispute | None | Unset):
        answered (AlreadyAnsweredDetail | None | Unset):
        waiting_peer_name (None | str | Unset):
    """

    id: str
    kind: str
    options: list[InboxOption]
    proposal: None | Proposal | Unset = UNSET
    escalation: Escalation | None | Unset = UNSET
    question_set: ConversationQuestionSet | None | Unset = UNSET
    dispute: Dispute | None | Unset = UNSET
    answered: AlreadyAnsweredDetail | None | Unset = UNSET
    waiting_peer_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.already_answered_detail import AlreadyAnsweredDetail  # noqa: PLC0415
        from ..models.conversation_question_set import ConversationQuestionSet  # noqa: PLC0415
        from ..models.dispute import Dispute  # noqa: PLC0415
        from ..models.escalation import Escalation  # noqa: PLC0415
        from ..models.proposal import Proposal  # noqa: PLC0415

        id = self.id

        kind = self.kind

        options = []
        for options_item_data in self.options:
            options_item = options_item_data.to_dict()
            options.append(options_item)

        proposal: dict[str, Any] | None | Unset
        if isinstance(self.proposal, Unset):
            proposal = UNSET
        elif isinstance(self.proposal, Proposal):
            proposal = self.proposal.to_dict()
        else:
            proposal = self.proposal

        escalation: dict[str, Any] | None | Unset
        if isinstance(self.escalation, Unset):
            escalation = UNSET
        elif isinstance(self.escalation, Escalation):
            escalation = self.escalation.to_dict()
        else:
            escalation = self.escalation

        question_set: dict[str, Any] | None | Unset
        if isinstance(self.question_set, Unset):
            question_set = UNSET
        elif isinstance(self.question_set, ConversationQuestionSet):
            question_set = self.question_set.to_dict()
        else:
            question_set = self.question_set

        dispute: dict[str, Any] | None | Unset
        if isinstance(self.dispute, Unset):
            dispute = UNSET
        elif isinstance(self.dispute, Dispute):
            dispute = self.dispute.to_dict()
        else:
            dispute = self.dispute

        answered: dict[str, Any] | None | Unset
        if isinstance(self.answered, Unset):
            answered = UNSET
        elif isinstance(self.answered, AlreadyAnsweredDetail):
            answered = self.answered.to_dict()
        else:
            answered = self.answered

        waiting_peer_name: None | str | Unset
        if isinstance(self.waiting_peer_name, Unset):
            waiting_peer_name = UNSET
        else:
            waiting_peer_name = self.waiting_peer_name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Kind": kind,
                "Options": options,
            }
        )
        if proposal is not UNSET:
            field_dict["Proposal"] = proposal
        if escalation is not UNSET:
            field_dict["Escalation"] = escalation
        if question_set is not UNSET:
            field_dict["QuestionSet"] = question_set
        if dispute is not UNSET:
            field_dict["Dispute"] = dispute
        if answered is not UNSET:
            field_dict["Answered"] = answered
        if waiting_peer_name is not UNSET:
            field_dict["WaitingPeerName"] = waiting_peer_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.already_answered_detail import AlreadyAnsweredDetail  # noqa: PLC0415
        from ..models.conversation_question_set import ConversationQuestionSet  # noqa: PLC0415
        from ..models.dispute import Dispute  # noqa: PLC0415
        from ..models.escalation import Escalation  # noqa: PLC0415
        from ..models.inbox_option import InboxOption  # noqa: PLC0415
        from ..models.proposal import Proposal  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        kind = d.pop("Kind")

        options = []
        _options = d.pop("Options")
        for options_item_data in _options:
            options_item = InboxOption.from_dict(options_item_data)

            options.append(options_item)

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

        def _parse_escalation(data: object) -> Escalation | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                escalation_type_0 = Escalation.from_dict(data)

                return escalation_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(Escalation | None | Unset, data)

        escalation = _parse_escalation(d.pop("Escalation", UNSET))

        def _parse_question_set(data: object) -> ConversationQuestionSet | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                question_set_type_0 = ConversationQuestionSet.from_dict(data)

                return question_set_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ConversationQuestionSet | None | Unset, data)

        question_set = _parse_question_set(d.pop("QuestionSet", UNSET))

        def _parse_dispute(data: object) -> Dispute | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                dispute_type_0 = Dispute.from_dict(data)

                return dispute_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(Dispute | None | Unset, data)

        dispute = _parse_dispute(d.pop("Dispute", UNSET))

        def _parse_answered(data: object) -> AlreadyAnsweredDetail | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                answered_type_0 = AlreadyAnsweredDetail.from_dict(data)

                return answered_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AlreadyAnsweredDetail | None | Unset, data)

        answered = _parse_answered(d.pop("Answered", UNSET))

        def _parse_waiting_peer_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        waiting_peer_name = _parse_waiting_peer_name(d.pop("WaitingPeerName", UNSET))

        inbox_item_detail = cls(
            id=id,
            kind=kind,
            options=options,
            proposal=proposal,
            escalation=escalation,
            question_set=question_set,
            dispute=dispute,
            answered=answered,
            waiting_peer_name=waiting_peer_name,
        )

        inbox_item_detail.additional_properties = d
        return inbox_item_detail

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
